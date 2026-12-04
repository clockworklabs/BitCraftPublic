using System;
using System.Collections.Generic;
using BitCraft.Spacetime;

namespace BitCraft.Onboarding.New
{
    public class OnRecoveryChest : OnboardingEvent
    {
        public override string Description => "Triggers when the local player loses an item for the first time and it goes to recovery.";

        public override void Activate()
        {
            base.Activate();
            SpacetimeService.conn.Db.LostItemsState.OnInsert += OnInsert;
        }

        public override void Deactivate()
        {
            base.Deactivate();
            SpacetimeService.conn.Db.LostItemsState.OnInsert -= OnInsert;
        }

        private void OnInsert(EventContext context, LostItemsState row)
        {
            if (row.OwnerEntityId == Player.LocalEntityId)
            {
                TriggerEvent();
            }
        }
    }
}