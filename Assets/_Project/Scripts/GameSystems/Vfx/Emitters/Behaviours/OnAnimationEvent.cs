using System;
using Sirenix.OdinInspector;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using Key = BitCraft.VFX.VfxEvents.AnimEventKey;

namespace BitCraft.VFX.Emitters
{
    [Serializable, MovedFrom(false, "BitCraft.VFX.Emitters", null, "PlayVFXOnAnimationEvent")]
    public class OnAnimationEvent : VFXSourceBehaviour
    {
        [SerializeField]
        private string animationEventName;

        [SerializeField]
        private VfxReference effect;

        [SerializeField]
        private bool looping;

        [SerializeField, ShowIf(nameof(looping))]
        private float loopDuration;

        [SerializeField]
        private bool dontPlayIfInTransition;

        [SerializeField, ShowIf(nameof(dontPlayIfInTransition))]
        private Animator animator;

        private SubscriptionDictionary<Key>.SubscriptionToken _token;

        public override void OnEnable()
        {
            var key = new VfxEvents.AnimEventKey() { EntityId = EntityId, EventName = animationEventName };
            _token = VfxEvents.OnAnimationEventByEntity.Subscribe(key, PlayVFX);
        }

        public override void OnDisable()
        {
            VfxEvents.OnAnimationEventByEntity.Unsubscribe(_token);
        }

        public override string GetDescription()
        {
            return
                "Fires off a once-off VFX when a certain animation event is hit on the entity this is attached to. " +
                "You can view the available events in VFXHub.";
        }

        private void PlayVFX()
        {
            if (!CanPlay())
            {
                return;
            }

            if (looping)
            {
                var inst = Vfx.CreateInstance(effect, GameObject);
                inst.transform.position = Transform.position;
                inst.StopAfterDuration(loopDuration);
            }
            else
            {
                Vfx.PlayOneShot(effect, Transform);
            }
        }

        private bool CanPlay()
        {
            if (!dontPlayIfInTransition || animator == null)
            {
                return true;
            }

            return !animator.IsInTransition(PlayerAnimator.UpperBodyWhileMovingLayer);
        }
    }
}