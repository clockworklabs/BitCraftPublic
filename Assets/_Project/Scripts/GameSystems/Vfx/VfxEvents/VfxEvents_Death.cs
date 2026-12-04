using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace BitCraft.VFX
{
    public static partial class VfxEvents
    {
        public static readonly SubscriptionDictionary<ulong> OnDeath = new();

        public static void RaiseDeathEvent(ulong entityId)
        {
            OnDeath.RaiseEvent(entityId);
        }
    }
}