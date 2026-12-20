using System.Collections.Generic;
using UnityEngine;

namespace BitCraft.Animations
{
    /// <summary>
    /// Lightweight secondary motion for bone chains (ears, tails): each bone below a root is simulated as a
    /// Verlet particle that is pulled back towards its animated pose, keeps its bone length, and is kept out
    /// of <see cref="SpringBoneCollider"/>s. Bone rotations are then aimed at the simulated positions.
    ///
    /// Replaces a paid Asset Store package on the goat prefabs; serialized field names match that package
    /// for the options used so existing tuning carried over unchanged.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public class SpringBone : MonoBehaviour
    {
        [SerializeField] private Transform m_Root;
        [SerializeField] private List<Transform> m_Roots = new();
        [Tooltip("Simulation steps per second.")]
        [SerializeField] private float m_UpdateRate = 60f;

        [Tooltip("How quickly motion dies out.")]
        [SerializeField, Range(0f, 1f)] private float m_Damping = 0.1f;
        [Tooltip("How strongly bones are pulled back to their animated pose each step.")]
        [SerializeField, Range(0f, 1f)] private float m_Elasticity = 0.1f;
        [Tooltip("Limits how far bones may drift from their animated pose.")]
        [SerializeField, Range(0f, 1f)] private float m_Stiffness = 0.1f;
        [Tooltip("How much of this object's own movement is ignored by the bones (1 = move rigidly with it).")]
        [SerializeField, Range(0f, 1f)] private float m_Inert = 0f;
        [Tooltip("Speed kept when sliding against colliders (0 = full friction).")]
        [SerializeField, Range(0f, 1f)] private float m_Friction = 0f;
        [Tooltip("Particle radius used against colliders.")]
        [SerializeField] private float m_Radius = 0f;

        [Tooltip("Adds a virtual bone after each leaf, this fraction of the leaf's length.")]
        [SerializeField] private float m_EndLength = 0f;
        [Tooltip("Adds a virtual bone after each leaf at this local offset (used when EndLength is 0).")]
        [SerializeField] private Vector3 m_EndOffset = Vector3.zero;
        [SerializeField] private Vector3 m_Gravity = Vector3.zero;
        [SerializeField] private Vector3 m_Force = Vector3.zero;
        [SerializeField, Range(0f, 1f)] private float m_BlendWeight = 1f;

        [SerializeField] private List<SpringBoneCollider> m_Colliders = new();
        [SerializeField] private List<Transform> m_Exclusions = new();

        private const int MaxStepsPerFrame = 3;

        private sealed class Particle
        {
            public Transform Transform;       // null for a virtual end particle
            public int Parent = -1;
            public int ChildCount;
            public Vector3 Position;
            public Vector3 PreviousPosition;
            public Vector3 AnimatedPosition;
            public Vector3 EndLocalOffset;     // for virtual particles, relative to the parent bone
            public Vector3 InitialLocalPosition;
            public Quaternion InitialLocalRotation;
            public float Length;
            public int Root;                   // index of this chain's root particle

            public Quaternion AnimatedRotation;

            // Root particles only: the root bone's rigid motion since last frame, which carries the chain
            // along (translation and rotation, so chains follow the body through turns, not only moves).
            public Vector3 LastRootPosition;
            public Quaternion LastRootRotation = Quaternion.identity;
            public Vector3 MoveFrom;
            public Vector3 MoveTo;
            public Quaternion MoveRotation = Quaternion.identity;
        }

        private readonly List<Particle> _particles = new();
        private float _time;

        private void OnEnable()
        {
            Setup();
        }

        private void OnDisable()
        {
            RestoreInitialPose();
        }

        private void OnValidate()
        {
            m_UpdateRate = Mathf.Max(1f, m_UpdateRate);
        }

        private void Setup()
        {
            _particles.Clear();
            if (m_Root != null)
            {
                AddChain(m_Root, -1);
            }

            foreach (var root in m_Roots)
            {
                if (root != null && root != m_Root)
                {
                    AddChain(root, -1);
                }
            }

            ResetParticles();
        }

        private void AddChain(Transform bone, int parent)
        {
            var index = _particles.Count;
            var particle = new Particle
            {
                Transform = bone,
                Parent = parent,
                Root = parent >= 0 ? _particles[parent].Root : index,
                InitialLocalPosition = bone.localPosition,
                InitialLocalRotation = bone.localRotation,
            };
            _particles.Add(particle);
            if (parent >= 0)
            {
                _particles[parent].ChildCount++;
            }

            var hasChild = false;
            foreach (Transform child in bone)
            {
                if (m_Exclusions.Contains(child))
                {
                    continue;
                }

                hasChild = true;
                AddChain(child, index);
            }

            if (!hasChild && (m_EndLength > 0f || m_EndOffset != Vector3.zero))
            {
                Vector3 endOffset;
                if (m_EndLength > 0f && parent >= 0)
                {
                    var parentBone = _particles[parent].Transform;
                    endOffset = bone.InverseTransformPoint(bone.position * 2f - parentBone.position) * m_EndLength;
                }
                else
                {
                    endOffset = m_EndOffset;
                }

                _particles.Add(new Particle { Parent = index, Root = particle.Root, EndLocalOffset = endOffset });
                particle.ChildCount++;
            }
        }

        private void ResetParticles()
        {
            ReadAnimatedPose();
            foreach (var p in _particles)
            {
                p.Position = p.PreviousPosition = p.AnimatedPosition;
                p.LastRootPosition = p.MoveFrom = p.MoveTo = p.AnimatedPosition;
                p.LastRootRotation = p.AnimatedRotation;
                p.MoveRotation = Quaternion.identity;
            }
        }

        private void RestoreInitialPose()
        {
            foreach (var p in _particles)
            {
                if (p.Transform != null)
                {
                    p.Transform.localPosition = p.InitialLocalPosition;
                    p.Transform.localRotation = p.InitialLocalRotation;
                }
            }
        }

        // Runs before the Animator: reset bones the animation doesn't drive, so our rotations don't accumulate.
        private void Update()
        {
            RestoreInitialPose();
        }

        private void LateUpdate()
        {
            if (_particles.Count == 0 || m_BlendWeight <= 0f)
            {
                return;
            }

            ReadAnimatedPose();
            ComputeRootMotion();

            var step = 1f / m_UpdateRate;
            _time += Time.deltaTime;
            var steps = 0;
            while (_time >= step && steps < MaxStepsPerFrame)
            {
                _time -= step;
                Simulate(step, steps == 0);
                steps++;
            }

            if (steps == 0)
            {
                SkipUpdate();
            }
            else if (steps == MaxStepsPerFrame)
            {
                _time = 0f;
            }

            ApplyToBones();
        }

        private void ComputeRootMotion()
        {
            foreach (var p in _particles)
            {
                if (p.Parent >= 0)
                {
                    continue;
                }

                p.MoveFrom = p.LastRootPosition;
                p.MoveTo = p.AnimatedPosition;
                p.MoveRotation = p.AnimatedRotation * Quaternion.Inverse(p.LastRootRotation);
                p.LastRootPosition = p.AnimatedPosition;
                p.LastRootRotation = p.AnimatedRotation;
            }
        }

        // Moves a particle (and its previous position, so no velocity is added) rigidly with its chain root's
        // motion since last frame. weight 1 = fully along, 0 = stays where it is in world space.
        private void CarryWithRoot(Particle p, float weight)
        {
            if (weight <= 0f)
            {
                return;
            }

            var root = _particles[p.Root];
            var rotation = Quaternion.Slerp(Quaternion.identity, root.MoveRotation, weight);
            var pivot = root.MoveFrom;
            var destination = Vector3.Lerp(root.MoveFrom, root.MoveTo, weight);
            p.Position = destination + rotation * (p.Position - pivot);
            p.PreviousPosition = destination + rotation * (p.PreviousPosition - pivot);
        }

        // Frames with no simulation step (frame rate above m_UpdateRate) would otherwise aim the bones at
        // positions left behind by the moving, turning body, making chains flick between steps.
        // Carry the particles along with their root and re-apply the shape constraints instead.
        private void SkipUpdate()
        {
            foreach (var p in _particles)
            {
                if (p.Parent < 0)
                {
                    p.PreviousPosition = p.Position = p.AnimatedPosition;
                    continue;
                }

                CarryWithRoot(p, 1f);

                var parent = _particles[p.Parent];
                var target = parent.Position + (p.AnimatedPosition - parent.AnimatedPosition);
                ApplyStiffness(p, target);
                KeepLength(p, parent);
            }
        }

        private void ApplyStiffness(Particle p, Vector3 target)
        {
            if (m_Stiffness <= 0f)
            {
                return;
            }

            var maxDrift = p.Length * (1f - m_Stiffness) * 2f;
            var drift = p.Position - target;
            if (drift.sqrMagnitude > maxDrift * maxDrift)
            {
                p.Position = target + drift.normalized * maxDrift;
            }
        }

        private static void KeepLength(Particle p, Particle parent)
        {
            var fromParent = p.Position - parent.Position;
            if (fromParent.sqrMagnitude > 1e-12f)
            {
                p.Position = parent.Position + fromParent.normalized * p.Length;
            }
        }

        private void ReadAnimatedPose()
        {
            foreach (var p in _particles)
            {
                if (p.Transform != null)
                {
                    p.AnimatedPosition = p.Transform.position;
                    p.AnimatedRotation = p.Transform.rotation;
                }
                else
                {
                    p.AnimatedPosition = _particles[p.Parent].Transform.TransformPoint(p.EndLocalOffset);
                }

                if (p.Parent >= 0)
                {
                    p.Length = Vector3.Distance(_particles[p.Parent].AnimatedPosition, p.AnimatedPosition);
                }
            }
        }

        private void Simulate(float dt, bool firstStep)
        {
            var external = (m_Gravity + m_Force) * (dt * dt);

            foreach (var p in _particles)
            {
                if (p.Parent < 0)
                {
                    p.PreviousPosition = p.Position;
                    p.Position = p.AnimatedPosition;
                    continue;
                }

                if (firstStep)
                {
                    CarryWithRoot(p, m_Inert);
                }

                var velocity = (p.Position - p.PreviousPosition) * (1f - m_Damping);
                p.PreviousPosition = p.Position;
                p.Position += velocity + external;
            }

            foreach (var p in _particles)
            {
                if (p.Parent < 0)
                {
                    continue;
                }

                var parent = _particles[p.Parent];
                var restOffset = p.AnimatedPosition - parent.AnimatedPosition;
                var target = parent.Position + restOffset;

                p.Position += (target - p.Position) * m_Elasticity;

                ApplyStiffness(p, target);

                foreach (var collider in m_Colliders)
                {
                    if (collider != null && collider.isActiveAndEnabled && collider.Collide(ref p.Position, m_Radius * Mathf.Abs(transform.lossyScale.x)))
                    {
                        p.PreviousPosition = Vector3.Lerp(p.Position, p.PreviousPosition, m_Friction);
                    }
                }

                KeepLength(p, parent);
            }
        }

        private void ApplyToBones()
        {
            foreach (var p in _particles)
            {
                if (p.Parent < 0)
                {
                    continue;
                }

                var parent = _particles[p.Parent];
                if (parent.Transform == null || parent.ChildCount != 1)
                {
                    continue;
                }

                // Measure the child's direction now, after ancestors further up the chain were rotated this
                // frame: the animated direction is stale by then and would apply their rotation a second time.
                var parentPosition = parent.Transform.position;
                var currentChild = p.Transform != null ? p.Transform.position : parent.Transform.TransformPoint(p.EndLocalOffset);
                var currentDirection = currentChild - parentPosition;
                var simulatedDirection = Vector3.Lerp(currentChild, p.Position, m_BlendWeight) - parentPosition;
                if (currentDirection.sqrMagnitude < 1e-12f || simulatedDirection.sqrMagnitude < 1e-12f)
                {
                    continue;
                }

                parent.Transform.rotation = Quaternion.FromToRotation(currentDirection, simulatedDirection) * parent.Transform.rotation;
            }
        }
    }
}