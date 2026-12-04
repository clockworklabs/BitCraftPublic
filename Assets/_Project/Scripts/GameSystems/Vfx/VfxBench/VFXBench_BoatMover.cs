using System;
using BitCraft.VFX.Emitters;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft
{
    public class VFXBench_BoatMover : MonoBehaviour
    {
        public float speed = 20;
        public float minWindSpeedMult = 0.4f;
        public float midWindSpeedMult = 0.75f;

        [Range(-90, 90)]
        public float turnAngle = 0;

        public bool isPlayer;

        [ShowIf("isPlayer")]
        public Animator animator;

        public SailBillowVfx billowVfx;

        [HorizontalGroup("Wind", width: 30), HideLabel]
        public bool overrideWindAlignment = false;

        [HorizontalGroup("Wind"), Range(0, 1), OnValueChanged(nameof(WindChanged))]
        public float windAlignment;

        private bool isMoving;

        private void Update()
        {
            if (billowVfx && overrideWindAlignment)
            {
                billowVfx.SetDebugAlignment(windAlignment);
            }

            if (!isMoving)
            {
                return;
            }

            var alignment = (WindSystem.ContributionLevel)Mathf.RoundToInt(windAlignment * 2.0f);
            var s = speed * alignment switch
            {
                WindSystem.ContributionLevel.None => minWindSpeedMult,
                WindSystem.ContributionLevel.Mid => midWindSpeedMult,
                _ => 1.0f
            };

            transform.position += transform.forward * s * Time.deltaTime;
            transform.Rotate(Vector3.up, turnAngle * Time.deltaTime);
        }

        [Button, HideIf("isMoving")]
        public void Go()
        {
            isMoving = true;

            if (isPlayer)
            {
                transform.position = new Vector3(transform.position.x, 5.0f, transform.position.z);

                animator.SetBool("IsSwimming", true);
                animator.SetBool("IsRunning", true);
                animator.SetBool("IsMoving", true);
            }
        }

        [Button, ShowIf("isMoving")]
        public void Stop()
        {
            isMoving = false;
            if (isPlayer)
            {
                animator.SetBool("IsMoving", false);
            }
        }

        private void WindChanged()
        {
            overrideWindAlignment = true;
        }
    }
}