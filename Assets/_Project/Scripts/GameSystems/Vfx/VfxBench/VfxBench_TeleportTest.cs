using System;
using System.Collections;
using System.Collections.Generic;
using BitCraft.Audio;
using BitCraft.StaticData;
using BitCraft.VFX.Emitters;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.VFX
{
    public class VfxBench_TeleportTest : MonoBehaviour
    {
        public Animator animator;
        public Animator tpAnimator;
        public float teleportChannelTime = 6.0f;

        private const float teleportEndAnimTime = 1.708f;
        private bool firstEnable = true;
        private ulong entityId;
        private bool _swimming;

        private void Start()
        {
            entityId = GetComponent<IEntity>().EntityId;
            StartCoroutine(AnimLoop());
        }

        private void OnEnable()
        {
            if (!firstEnable)
            {
                StartCoroutine(AnimLoop());
            }
            firstEnable = false;
        }

        [Button]
        private void ToggleSwimming()
        {
            _swimming = !_swimming;
            animator.SetBool("IsSwimming", _swimming);
            TeleportVfx.IsSwimmingDebug = _swimming;
        }

        private IEnumerator AnimLoop()
        {
            while (true)
            {
                tpAnimator.SetBool("IsSwimming", _swimming);
                VfxEvents.RaiseTeleportStartEvent(entityId);
                if (!_swimming)
                {
                    animator.SetInteger("BaseActionID", 1006);
                    animator.SetTrigger("BaseActionStartTrigger");
                }
                yield return new WaitForSeconds(teleportChannelTime - teleportEndAnimTime);

                VfxEvents.RaiseTeleportEndEvent(entityId);
                if (!_swimming)
                {
                    animator.SetTrigger("BaseActionEndTrigger");
                }
                yield return new WaitForSeconds(teleportEndAnimTime);

                yield return new WaitForSeconds(2.0f);

                VfxEvents.RaiseTeleportArriveEvent(entityId);
                if (!_swimming)
                {
                    animator.CrossFade("Teleport-Arrive", 0);
                }
                yield return new WaitForSeconds(4.0f);
            }
        }
    }
}