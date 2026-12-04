using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class OnCollectibleDeactivated : OnboardingEvent
    {
        [SerializeField]
        private Collectible collectible;

        public override string Description =>
            "Triggers when the player deactivates a particular collectible, this can be taking off an item of clothing, " +
            "or storing a deployable. If collectible is null, then triggers when anything is deactivated. Will also trigger " +
            "if the chosen collectible is already inactive.";

        public override void Activate()
        {
            base.Activate();
            SpacetimeService.conn.Db.VaultState.OnUpdate +=  VaultStateOnUpdate;
            if (collectible != null)
            {
                CheckVault(VaultState.Get(Player.LocalEntityId), null);
            }
        }

        public override void Deactivate()
        {
            base.Deactivate();
            SpacetimeService.conn.Db.VaultState.OnUpdate -= VaultStateOnUpdate;
        }

        private void VaultStateOnUpdate(EventContext update, VaultState oldValue, VaultState newValue)
        {
            if (newValue.EntityId != Player.LocalEntityId)
            {
                return;
            }

            var newlyDeactivatedItems = oldValue.Collectibles.Join(newValue.Collectibles,
                    oldColl => oldColl.Id,
                    newColl => newColl.Id,
                    (oldColl, newColl) => new { oldColl, newColl })
                .Where(pair => pair.oldColl.Activated && !pair.newColl.Activated)
                .Select(pair => pair.newColl).ToList();

            if (newlyDeactivatedItems.Any())
            {
                CheckVault(newValue, newlyDeactivatedItems);
            }
        }

        private void CheckVault(VaultState vaultState, List<VaultCollectible> newlyDeactivatedItems)
        {
            if (collectible == null)
            {
                TriggerEvent();
                return;
            }

            var collectiblesToCheck = newlyDeactivatedItems ?? vaultState.Collectibles;
            foreach (var c in collectiblesToCheck)
            {
                if (c.Id == collectible.id && !c.Activated)
                {
                    TriggerEvent();
                    break;
                }
            }
        }
    }
}