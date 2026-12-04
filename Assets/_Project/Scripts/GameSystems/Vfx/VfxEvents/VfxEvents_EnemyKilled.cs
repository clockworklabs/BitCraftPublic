using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace BitCraft.VFX
{
    public static partial class VfxEvents
    {
        public struct EnemyKilledKey
        {
            public ulong EnemyEntityId;
        }
        public static readonly SubscriptionDictionary<EnemyKilledKey> OnEnemyKilled = new();

        public static void RaiseEnemyKilled(ulong enemyEntityId)
        {
            var key = new EnemyKilledKey() { EnemyEntityId = enemyEntityId };
            OnEnemyKilled.RaiseEvent(key);
        }
    }
}