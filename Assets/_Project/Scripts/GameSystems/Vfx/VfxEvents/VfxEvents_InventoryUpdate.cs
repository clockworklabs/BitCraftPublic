using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Serialization;

namespace BitCraft.VFX
{
    public static partial class VfxEvents
    {
        public static readonly SubscriptionDictionary<ulong, InventoryState> OnInventoryUpdate = new();

        private static void RaiseInventoryUpdateEvent(ulong entityId, InventoryState newInventory)
        {
            OnInventoryUpdate.RaiseEvent(entityId, newInventory);
        }
    }
}