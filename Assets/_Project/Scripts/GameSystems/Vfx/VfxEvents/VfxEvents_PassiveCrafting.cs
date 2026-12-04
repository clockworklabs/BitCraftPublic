using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Serialization;

namespace BitCraft.VFX
{
    public static partial class VfxEvents
    {
        public enum PassiveCraftEventType
        {
            Started,
            Completed,
            ItemCollected,
            AllItemsCollected,
            Cancelled
        }

        public struct PassiveCraftEventKey
        {
            public ulong BuildingId;
        }

        public struct PassiveCraftEventArgs
        {
            public PassiveCraftEventType EventType;
            public int InventoryIndex;
            public int PocketId;
        }

        public static readonly SubscriptionDictionary<PassiveCraftEventKey, PassiveCraftEventArgs> OnPassiveCraftEvent = new();

        public static void RaisePassiveCraftEvent(ulong buildingId, PassiveCraftEventType eventType, int inventoryIndex, int pocketId)
        {
            var key = new PassiveCraftEventKey { BuildingId = buildingId };
            var args = new PassiveCraftEventArgs { EventType = eventType, InventoryIndex = inventoryIndex, PocketId = pocketId };

            OnPassiveCraftEvent.RaiseEvent(key, args);
        }
    }
}