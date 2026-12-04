using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using SpacetimeDB;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Serialization;

namespace BitCraft.VFX
{
    public static partial class VfxEvents
    {
        public static readonly SubscriptionDictionary<ulong> OnExtractAnimationEnded = new();
    }
}