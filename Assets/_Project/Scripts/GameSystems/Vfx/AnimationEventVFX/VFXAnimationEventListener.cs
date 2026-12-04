using System;
using Sirenix.OdinInspector;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace BitCraft.VFX
{
    public class VFXAnimationEventListener : MonoBehaviour
    {
        public event Action<string> OnVfxAnimationEvent;
        private IEntity entity;

        private void Awake()
        {
            entity = GetComponentInParent<IEntity>();
        }

        // Automatically called by AnimationEvents on the animation timeline
        public void VFXEvent(AnimationEvent ev)
        {
            ulong entityId = 0;
            if (entity != null)
                entityId = entity.EntityId;

            VfxEvents.RaiseAnimEvent(ev.stringParameter, entityId);
            OnVfxAnimationEvent?.Invoke(ev.stringParameter);
        }
    }
}