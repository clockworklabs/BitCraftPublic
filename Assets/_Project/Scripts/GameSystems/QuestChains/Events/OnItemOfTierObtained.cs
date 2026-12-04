using System.Linq;
using BitCraft.Spacetime;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class OnItemOfTierObtained : OnboardingEvent
    {
        [SerializeField]
        private int tier = 1;

        public override string Description => "Triggers when the player obtains an item of a certain tier or above.";

        public override void Activate()
        {
            base.Activate();
            SpacetimeService.conn.Db.InventoryState.OnInsert += OnInventoryInserted;
            SpacetimeService.conn.Db.InventoryState.OnUpdate += InventoriesTable_OnUpdate;
            CheckInventories();
        }

        public override void Deactivate()
        {
            base.Deactivate();
            SpacetimeService.conn.Db.InventoryState.OnInsert -= OnInventoryInserted;
            SpacetimeService.conn.Db.InventoryState.OnUpdate -= InventoriesTable_OnUpdate;
        }

        private void InventoriesTable_OnUpdate(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
        {
            OnInventoryInserted(dbEvent, newValue);
        }

        private void OnInventoryInserted(EventContext dbEvent, InventoryState inventory)
        {
            if (!inventory.IsOwnedByPlayerOrTheirDeployable(Player.Local))
            {
                return;
            }

            CheckInventories();
        }

        private void CheckInventories()
        {
            if (HasTriggered)
            {
                return;
            }

            foreach (var inventory in InventoryState.GetNearbyPlayerInventories(Player.Local))
            {
                CheckInventory(inventory);
            }
            CheckInventory(Player.Local.Toolbelt);
        }

        private void CheckInventory(InventoryState inv)
        {
            if (HasTriggered)
            {
                return;
            }

            foreach (var pocket in inv.Pockets)
            {
                if (pocket?.Contents == null || pocket.Contents.ItemType != ItemType.Item || pocket.Contents.Quantity <= 0)
                {
                    continue;
                }
                var tools = ToolDesc.Get(pocket.Contents.ItemId);
                if (tools == null)
                {
                    continue;
                }
                if (tools.Any((a) => a.Level >= tier))
                {
                    TriggerEvent();
                    return;
                }
            }
        }
    }
}