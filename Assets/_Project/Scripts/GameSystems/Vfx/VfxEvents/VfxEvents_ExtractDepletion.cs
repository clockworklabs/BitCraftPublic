using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace BitCraft.VFX
{
    public static partial class VfxEvents
    {
        public struct ExtractDepletionKey
        {
            public ulong ExtractEntityId;

            public override int GetHashCode()
            {
                return ExtractEntityId.GetHashCode();
            }
        }
        public struct ExtractDepletionArgs
        {
            public ulong PlayerEntityId;
            public Player Player;
        }

        public static readonly SubscriptionDictionary<ExtractDepletionKey, ExtractDepletionArgs> OnExtractDepleted = new();

        public static void RaiseExtractDepleted(ulong extractEntityId, ulong playerEntityId, Player triggeringPlayer)
        {
            var key = new ExtractDepletionKey() { ExtractEntityId = extractEntityId };
            OnExtractDepleted.RaiseEvent(key, new ExtractDepletionArgs { PlayerEntityId = playerEntityId, Player = triggeringPlayer });
        }
    }
}