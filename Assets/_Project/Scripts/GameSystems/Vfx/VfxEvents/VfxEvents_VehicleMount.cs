using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Serialization;

namespace BitCraft.VFX
{
    public static partial class VfxEvents
    {
        public struct MountDeployableEventKey
        {
            public ulong PlayerEntityId;
        }

        public struct MountDeployableEventArgs
        {
            public Vector3 SourcePos;
            public Vector3 DestinationPos;
            public int DeployableTypeId;
        }

        public static readonly SubscriptionDictionary<MountDeployableEventKey, MountDeployableEventArgs> OnDeployableMounted = new();

        public static void RaiseDeployableMountedEvent(ulong playerId, Vector3 sourcePos, Vector3 destPos, int deployableTypeId)
        {
            var key = new MountDeployableEventKey { PlayerEntityId = playerId };
            var args = new MountDeployableEventArgs { SourcePos = sourcePos, DestinationPos = destPos, DeployableTypeId = deployableTypeId };

            OnDeployableMounted.RaiseEvent(key, args);
        }
    }
}