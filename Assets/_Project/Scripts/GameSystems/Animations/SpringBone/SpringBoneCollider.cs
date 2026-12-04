using UnityEngine;

namespace BitCraft.Animations
{
    /// <summary>
    /// Sphere or capsule that <see cref="SpringBone"/> chains are kept outside of.
    /// Serialized field names follow the prefabs this replaced (see SpringBone).
    /// </summary>
    public class SpringBoneCollider : MonoBehaviour
    {
        public enum Axis { X, Y, Z }

        [SerializeField] private Axis m_Direction = Axis.Y;
        [SerializeField] private Vector3 m_Center = Vector3.zero;
        [Tooltip("Radius at the start of the capsule (or of the sphere when Height is 0).")]
        [SerializeField] private float m_Radius = 0.5f;
        [Tooltip("Total capsule height including the end caps. 0 makes this a sphere.")]
        [SerializeField] private float m_Height = 0f;
        [Tooltip("Radius at the end of the capsule. 0 uses Radius.")]
        [SerializeField] private float m_Radius2 = 0f;

        /// <summary>Pushes a particle of the given radius out of this collider. Returns true if it moved.</summary>
        public bool Collide(ref Vector3 position, float particleRadius)
        {
            var scale = Mathf.Abs(transform.lossyScale.x);
            var r0 = m_Radius * scale;
            var r1 = (m_Radius2 > 0f ? m_Radius2 : m_Radius) * scale;
            var center = transform.TransformPoint(m_Center);

            Vector3 a, b;
            var halfSegment = Mathf.Max(0f, m_Height * 0.5f - m_Radius) * scale;
            if (halfSegment <= 0f)
            {
                a = b = center;
            }
            else
            {
                var axis = m_Direction switch { Axis.X => transform.right, Axis.Z => transform.forward, _ => transform.up };
                a = center - axis * halfSegment;
                b = center + axis * halfSegment;
            }

            var ab = b - a;
            var t = ab.sqrMagnitude > 1e-8f ? Mathf.Clamp01(Vector3.Dot(position - a, ab) / ab.sqrMagnitude) : 0f;
            var closest = a + ab * t;
            var minDistance = Mathf.Lerp(r0, r1, t) + particleRadius;

            var offset = position - closest;
            var sqr = offset.sqrMagnitude;
            if (sqr >= minDistance * minDistance || sqr < 1e-12f)
            {
                return false;
            }

            position = closest + offset * (minDistance / Mathf.Sqrt(sqr));
            return true;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            var scale = Mathf.Abs(transform.lossyScale.x);
            Gizmos.DrawWireSphere(transform.TransformPoint(m_Center), m_Radius * scale);
        }
    }
}
