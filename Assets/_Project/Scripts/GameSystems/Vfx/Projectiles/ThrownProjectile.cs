using System;
using System.Collections;
using UnityEngine;

namespace BitCraft.VFX
{
    /// <summary>
    /// Cosmetic arcing projectile (e.g. a thrown snowball): flies a pooled vfx along an arc aimed at a point and bursts
    /// on the first thing it hits (a character, building, resource, enemy or the ground). If nothing is in the way it
    /// carries on past the aim point until it reaches the ground. Nothing here is server-authoritative.
    /// </summary>
    public static class ThrownProjectile
    {
        private const float Speed = 56f;
        private const float ArcFactor = 0.05f;
        private const float Scale = 4f;
        private const float MaxFlightSeconds = 3f;

        /// <summary>
        /// Solid scenery: buildings, walls, lamps, deployables, trees and rocks. Triggers on these layers (and anything on
        /// other layers, such as fake light volumes on Default) are not solid and are flown through.
        /// </summary>
        public static readonly int SolidMask = LayerMask.GetMask("BuildingColliders", "ResourceColliders");

        /// <summary>Players, npcs and enemies. Their colliders may be triggers, so those count as hits.</summary>
        public static readonly int BodyMask = LayerMask.GetMask("CharacterCollider", "EnemyColliders");

        private static readonly RaycastHit[] Hits = new RaycastHit[16];

        /// <summary>
        /// Flies <paramref name="projectile"/> from <paramref name="origin"/> toward <paramref name="aimPoint"/> and plays
        /// <paramref name="impact"/> where it hits. Colliders under <paramref name="ignore"/> (the thrower) are skipped.
        /// <paramref name="groundHeight"/> gives the height of whatever is solid under a point (terrain, or the top of a
        /// building with no colliders); the projectile bursts when it drops below it.
        /// </summary>
        public static void Fire(VfxReference projectile, VfxReference impact, Vector3 origin, Vector3 aimPoint, Transform ignore,
            Func<Vector3, float> groundHeight)
        {
            Runner.StartCoroutine(Fly(projectile, impact, origin, aimPoint, ignore, groundHeight));
        }

        private static IEnumerator Fly(VfxReference projectile, VfxReference impact, Vector3 origin, Vector3 aimPoint, Transform ignore,
            Func<Vector3, float> groundHeight)
        {
            var flightTime = Mathf.Max(0.1f, Vector3.Distance(origin, aimPoint) / Speed);
            var instance = projectile.IsValid ? Vfx.CreateInstance(projectile, null) : null;
            if (instance != null)
            {
                instance.transform.position = origin;
                instance.transform.localScale = Vector3.one * Scale; // Reapplied every use: releasing to the pool resets scale.
            }

            var previous = origin;
            var hitPoint = aimPoint;
            var elapsed = 0f;
            while (true)
            {
                elapsed += Time.deltaTime;
                // Past the aim point the arc simply continues downward.
                var next = EvaluateArc(origin, aimPoint, elapsed / flightTime);

                if (TryHit(previous, next, ignore, out var hit))
                {
                    hitPoint = hit;
                    break;
                }

                var ground = groundHeight != null ? groundHeight(next) : float.MinValue;
                if (next.y <= ground)
                {
                    // Falling onto the ground: burst at ground level. Running into the side of something taller
                    // (a building footprint): burst where the ball was, against its face.
                    hitPoint = previous.y > ground ? new Vector3(next.x, ground, next.z) : previous;
                    break;
                }

                if (elapsed >= MaxFlightSeconds)
                {
                    hitPoint = next;
                    break;
                }

                if (instance != null)
                {
                    var delta = next - previous;
                    if (delta.sqrMagnitude > 0.0001f)
                    {
                        instance.transform.rotation = Quaternion.LookRotation(delta, Vector3.up);
                    }

                    instance.transform.position = next;
                }

                previous = next;
                yield return null;
            }

            // Splat first, then remove the ball (and its trail) on the same frame so the burst hides the despawn.
            if (impact.IsValid)
            {
                Vfx.PlayOneShot(impact, hitPoint, Quaternion.identity, Vector3.one * Scale);
            }

            if (instance != null)
            {
                instance.ReleaseImmediate();
            }
        }

        private static bool TryHit(Vector3 from, Vector3 to, Transform ignore, out Vector3 point)
        {
            point = default;
            var delta = to - from;
            var distance = delta.magnitude;
            if (distance < 0.0001f)
            {
                return false;
            }

            var direction = delta / distance;
            var best = float.MaxValue;
            Nearest(Physics.RaycastNonAlloc(from, direction, Hits, distance, SolidMask, QueryTriggerInteraction.Ignore), ignore,
                ref best, ref point);
            Nearest(Physics.RaycastNonAlloc(from, direction, Hits, distance, BodyMask, QueryTriggerInteraction.Collide), ignore,
                ref best, ref point);
            return best < float.MaxValue;
        }

        private static void Nearest(int count, Transform ignore, ref float best, ref Vector3 point)
        {
            for (var i = 0; i < count; i++)
            {
                var hit = Hits[i];
                if (hit.distance >= best || (ignore != null && hit.collider.transform.IsChildOf(ignore)))
                {
                    continue;
                }

                best = hit.distance;
                point = hit.point;
            }
        }

        private static Vector3 EvaluateArc(Vector3 start, Vector3 end, float progress)
        {
            var flat = start + (end - start) * progress;
            var peak = Vector3.Distance(start, end) * ArcFactor;
            return flat + Vector3.up * (4f * peak * progress * (1f - progress));
        }

        private static MonoBehaviour _fallbackRunner;

        // Flights run on a long-lived object so they are not tied to whoever started them.
        private static MonoBehaviour Runner
        {
            get
            {
                if (SharedGameObject.Instance != null)
                {
                    return SharedGameObject.Instance;
                }

                if (_fallbackRunner == null)
                {
                    var go = new GameObject(nameof(ThrownProjectile) + "Runner") { hideFlags = HideFlags.HideAndDontSave };
                    _fallbackRunner = go.AddComponent<ProjectileRunner>();
                }

                return _fallbackRunner;
            }
        }

        private class ProjectileRunner : MonoBehaviour
        {
        }
    }
}