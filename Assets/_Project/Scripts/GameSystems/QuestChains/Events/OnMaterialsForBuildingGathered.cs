using System.Collections;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class OnMaterialsForBuildingGathered : OnboardingEvent
    {
        public override string Description =>
            "Triggers when the player has materials for a particular structure in their inventory.";

        [SerializeField]
        private ConstructionRecipe recipe;

        private ConstructionRecipeDesc _recipe;

        public override void Activate()
        {
            base.Activate();
            SpacetimeService.conn.Db.InventoryState.OnInsert += OnInventoryInserted;
            SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdated;
            _recipe = ConstructionRecipeDesc.Get(recipe.id);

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
            if (HasTriggered || !RecipeUtils.MeetsMaterialRequirements(_recipe.ConsumedItemStacks, 1,
                    InventoryState.GetNearbyPlayerInventories(Player.Local).ToArray()))
            {
                return;
            }

            TriggerEvent();
        }
    }
}