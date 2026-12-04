using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class OnFoodPickedUp : OnboardingEvent
    {
        [SerializeField, ToggleButtons("Any Food", "Specific Food", true), HideLabel, HorizontalGroup(100)]
        private bool anyFood = true;

        [SerializeField, HideIf("anyFood"), HorizontalGroup]
        private List<Food> foods;

        public override string Description => "Triggers when the player picks up any food item, or any item from a list.";

        public override void Activate()
        {
            base.Activate();
            SpacetimeService.conn.Db.InventoryState.OnInsert += OnInventoryInserted;
            SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdated;
            CheckInventory();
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

            CheckInventory();
        }

        private void CheckInventory()
        {
            if (HasTriggered)
            {
                return;
            }

            var food = InventoryState.GetNearbyPlayerInventories(Player.Local)
                .SelectMany(inventory => inventory.Pockets).FirstOrDefault(pocket =>
            {
                var contents = pocket?.Contents;
                if (contents == null || contents.ItemType != ItemType.Item || contents.Quantity <= 0)
                {
                    return false;
                }

                var pocketFood = FoodDesc.Get(contents.ItemId);

                if (pocketFood == null)
                {
                    return false;
                }

                if (anyFood)
                {
                    return true;
                }

                if (foods != null)
                {
                    return foods.Any(f => f.item.id == pocketFood.ItemId);
                }

                return false;
            })?.Contents?.Item;

            if (food == null)
            {
                return;
            }

            TextWildcards.TriggeringFood = food.Name;
            TriggerEvent();

            SpacetimeService.conn.Db.InventoryState.OnInsert -= OnInventoryInserted;
            SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdated;
        }
    }
}