using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Serialization;

namespace BitCraft.VFX
{
    public static partial class VfxEvents
    {
        public struct DespawnDeployableEventKey
        {
            public ulong DeployableEntityId;
        }

        public static readonly SubscriptionDictionary<DespawnDeployableEventKey> OnDeployableDespawn = new();

        public static void RaiseDeployableDespawnEvent(ulong deployableEntityId)
        {
            var key = new DespawnDeployableEventKey { DeployableEntityId = deployableEntityId };

            OnDeployableDespawn.RaiseEvent(key);
        }
    }
}