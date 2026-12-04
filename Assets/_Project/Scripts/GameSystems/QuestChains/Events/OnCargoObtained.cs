using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class OnCargoObtained : OnboardingEvent
    {
        public override string Description =>
            "Triggers when the player obtains cargo. Can be a particular cargo from a list, or any type of cargo.";

        [SerializeField, HideLabel, ToggleButtons("Any Cargo", "Specific Cargo", true), HorizontalGroup]
        private bool anyCargo;

        [SerializeField, HorizontalGroup, HideIf(nameof(anyCargo))]
        private List<Cargo> cargoes;

        public override void Activate()
        {
            base.Activate();
            SpacetimeService.conn.Db.InventoryState.OnInsert += OnInventoryInserted;
            SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdated;

            if (!anyCargo)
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
            if (!inventory.IsOwnedByPlayerOrTheirDeployable(Player.Local))
            {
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

            foreach (var inventory in InventoryState.GetNearbyPlayerInventories(Player.Local))
            {
                foreach (var pocket in inventory.Pockets)
                {
                    var contents = pocket?.Contents;
                    if (contents == null || contents.ItemType != ItemType.Cargo || contents.Quantity <= 0)
                    {
                        continue;
                    }

                    if (anyCargo || (cargoes != null && cargoes.Any(c => c.id == contents.ItemId)))
                    {
                        TriggerEvent();
                        return;
                    }
                }
            }
        }
    }
}