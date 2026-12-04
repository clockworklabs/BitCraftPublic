using System;
using BitCraft.IconsTool;
using Sirenix.OdinInspector;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using Key = BitCraft.VFX.VfxEvents.AnimEventKey;

namespace BitCraft.VFX.Emitters
{
    public class EmitVfxOnAnimationEvent : MonoBehaviour
    {
        [SerializeField]
        private VFXAnimationEventListener listener;

        [SerializeField]
        private string animationEventName;

        [SerializeField]
        private VfxReference effect;

        [SerializeField]
        private bool looping;

        [SerializeField, ShowIf(nameof(looping))]
        private float loopDuration;

        [SerializeField]
        private bool debugDevMode;

        [SerializeField, ShowIf(nameof(debugDevMode))]
        private GameObject devVfx;

        public void OnEnable()
        {
            listener.OnVfxAnimationEvent += OnAnimationEvent;
        }

        public void OnDisable()
        {
            listener.OnVfxAnimationEvent -= OnAnimationEvent;
        }

        private void OnAnimationEvent(string eventName)
        {
            if (eventName != animationEventName)
            {
                return;
            }

            if (debugDevMode)
            {
                DoDebugLogic();
                return;
            }

            if (looping)
            {
                var inst = Vfx.CreateInstance(effect, gameObject);
                inst.transform.position = transform.position;
                inst.StopAfterDuration(loopDuration);
            }
            else
            {
                Vfx.PlayOneShot(effect, transform);
            }
        }

        private void DoDebugLogic()
        {
            var inst = devVfx.GetOrAddComponent<VfxInstance>();
            inst.transform.position = transform.position;
            inst.Play();

            if (looping)
            {
                inst.StopAfterDuration(loopDuration);
            }
        }
    }
}