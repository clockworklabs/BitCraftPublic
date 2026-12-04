using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using SpacetimeDB;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace BitCraft.Onboarding.New
{
    public class OnItemEnteredDeployableInventory : OnboardingEvent
    {

        public override string Description =>
            $"Triggers when an item automatically enters the local player's deployable inventory following Extraction.";

        public override void Activate()
        {
            base.Activate();
            SpacetimeService.conn.Db.InventoryState.OnInsert += OnInventoryInserted;
            SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdated;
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
            if (HasTriggered)
            {
                return;
            }

            var isMyDeployable = SpacetimeService.conn.Db.DeployableStateV2.OwnerId.Filter(Player.LocalEntityId).Any(d => d.EntityId == inventory.OwnerEntityId);
            if (!isMyDeployable)
            {
                return;
            }

            if (dbEvent.Event is Event<Reducer>.Reducer reducer && reducer.ReducerEvent.Reducer is Reducer.Extract)
            {
                TriggerEvent();
            }
        }
    }
}