using System;
using System.Collections;
using System.Collections.Generic;
using BitCraft.Spacetime;
using BitCraft.VFX;
using UnityEngine;

namespace BitCraft
{
    public class AttackProjectile : MonoBehaviour
    {
        [SerializeField]
        private GameObject projectileHead;

        [SerializeField, Tooltip("How many metres high is the peak of its arc per meter it travels. For example, an arc factor of 0.2 means " +
                                 "that if the total distance to travel is 10 metres, its arc will peak at 2 metres.")]
        private float arcFactor = 0.2f;

        private float _flightTime;
        private Transform _target;

        public static void SpawnAndFire(VfxReference projectileVfx, Transform start, Transform target, float flightTime)
        {
            var vfx = Vfx.CreateInstance(projectileVfx, null);
            var projectile = vfx.GetComponent<AttackProjectile>();
            if (projectile == null)
            {
                Debug.LogError($"The projectile vfx with key {projectileVfx.key} is expected to have a " +
                               $"{nameof(AttackProjectile)} component on it.");
                return;
            }

            var startPos = start.position;
            var lookaheadPos = EvaluateArcingProjectilePosition(startPos, target.position, projectile.arcFactor, 0.01f);
            projectile.transform.position = startPos;
            projectile.transform.rotation = Quaternion.LookRotation(lookaheadPos - startPos, Vector3.up);

            vfx.Emit();
            projectile.StartCoroutine(projectile.Fly(vfx, target, flightTime));
        }

        private IEnumerator Fly(VfxInstance vfx, Transform target, float flightTime)
        {
            var start = transform.position;
            var targetPos = target.position;
            projectileHead.SetActive(true);

            var elapsed = 0.0f;
            while (elapsed < flightTime)
            {
                elapsed += Time.deltaTime;
                var progress = Mathf.Clamp01(elapsed / flightTime);
                if (target != null)
                {
                    targetPos = target.position;
                }

                var nextPos = EvaluateArcingProjectilePosition(start, targetPos, arcFactor, progress);
                transform.forward = nextPos - transform.position;
                transform.position = nextPos;

                yield return null;
            }

            projectileHead.SetActive(false);
            vfx.StopAndRelease();
        }

        private static Vector3 EvaluateArcingProjectilePosition(Vector3 start, Vector3 target, float arcFactor, float progress)
        {
            // Draw a straight line from the fire point to the target point. We will send the projectile along that path
            // but add some y to it to make it arc. We simply define a parabola running from (0,0) to (0, 1), with the 
            // turning point at halfway. Multiplying this parabola by some constant gives us whatever arc height we want.
            // Add the value of this parabola to the straight/flat line and we have our arcing projectile.

            var flatPos = Vector3.Lerp(start, target, progress);
            var maxArcHeight = Vector3.Magnitude(target - start) * arcFactor;
            var arcY = 4 * maxArcHeight * progress * (1 - progress);
            return flatPos + Vector3.up * arcY;
        }
    }
}