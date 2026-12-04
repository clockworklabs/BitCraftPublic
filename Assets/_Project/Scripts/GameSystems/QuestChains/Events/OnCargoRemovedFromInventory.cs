using BitCraft.Spacetime;

namespace BitCraft.Onboarding.New
{
    public class OnCargoRemovedFromInventory : OnboardingEvent
    {
        public override string Description =>
            "Triggers when cargo that was in the player's inventory is no longer there.";

        public override void Activate()
        {
            base.Activate();
            SpacetimeService.conn.Db.InventoryState.OnUpdate +=  InventoriesTable_OnUpdate;
        }

        public override void Deactivate()
        {
            base.Deactivate();
            SpacetimeService.conn.Db.InventoryState.OnUpdate -= InventoriesTable_OnUpdate;
        }

        private void InventoriesTable_OnUpdate(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
        {
            if (newValue.OwnerEntityId != Player.LocalEntityId || !newValue.HoldsCargo)
            {
                return;
            }

            for (int i = newValue.CargoIndex; i < newValue.Pockets.Count; i++)
            {
                bool hadCargoBefore = oldValue.Pockets[i].Contents != null;
                bool hasCargoAfter = newValue.Pockets[i].Contents != null;

                if (hadCargoBefore && !hasCargoAfter)
                {
                    TriggerEvent();
                    break;
                }
            }
        }
    }
}
