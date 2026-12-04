using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace BitCraft.Onboarding.New
{
    [MovedFrom(false, "BitCraft.Onboarding.New", null, "OnItemObtained")]
    public class OnItemInInventory : OnboardingEvent
    {
        private enum Mode
        {
            AllItems,
            AnyItem
        }

        [Serializable]
        private struct Item
        {
            [HorizontalGroup(50), HideLabel]
            public int count;

            [HorizontalGroup, HideLabel]
            public StaticData.Item item;

            public ItemStack ToItemStack()
            {
                return new ItemStack(item.id, count, ItemType.Item);
            }
        }

        public override string Description =>
            $"Triggers when the player has {(mode == Mode.AllItems ? "all listed items" : "any one stack of the listed items")} in their inventory. " +
            $"Leave blank for any inventory update.";

        [SerializeField]
        private Mode mode;

        [SerializeField]
        private List<Item> items;

        public override void Activate()
        {
            base.Activate();
            SpacetimeService.conn.Db.InventoryState.OnInsert += OnInventoryInserted;
            SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdated;

            if (!CheckingForAnyItem())
            {
                CheckItems();
            }
        }

        public override void Deactivate()
        {
            base.Deactivate();
            SpacetimeService.conn.Db.InventoryState.OnInsert -= OnInventoryInserted;
            SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdated;
        }

        private void OnInventoryUpdated(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
        {
            OnInventoryInserted(dbEvent, newValue);
        }

        private void OnInventoryInserted(EventContext dbEvent, InventoryState inventory)
        {
            if (HasTriggered || !inventory.IsOwnedByPlayerOrTheirDeployable(Player.Local))
            {
                return;
            }

            if (CheckingForAnyItem())
            {
                TriggerEvent();
                return;
            }

            CheckItems();
        }

        private void CheckItems()
        {
            if (HasTriggered)
            {
                return;
            }

            if (mode == Mode.AllItems)
            {
                if (InventoryState.HasInInventoryOrNearbyDeployableInventories(Player.Local, items.Select(i => i.ToItemStack())))
                {
                    TriggerEvent();
                }
            }
            else if (mode == Mode.AnyItem)
            {
                if (items.Any(i =>
                        InventoryState.HasInInventoryOrNearbyDeployableInventories(Player.Local,
                            new[] { i.ToItemStack() })))
                {
                    TriggerEvent();
                }
            }
        }

        private bool CheckingForAnyItem()
        {
            return items == null || items.Count == 0;
        }
    }
}