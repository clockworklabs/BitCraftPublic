using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace BitCraft.VFX
{
    public static partial class VfxEvents
    {
        public struct AnimEventKey
        {
            public ulong EntityId;
            public string EventName;
        }
        public static readonly SubscriptionDictionary<AnimEventKey> OnAnimationEventByEntity = new();

        public static void RaiseAnimEvent(string animEventName, ulong entityId)
        {
            var key = new AnimEventKey { EventName = animEventName, EntityId = entityId };
            OnAnimationEventByEntity.RaiseEvent(key);

            if (SpacetimeService.conn != null)
            {
                RaiseResourceHitByAnimEvent(entityId, animEventName);
            }
        }
    }
}