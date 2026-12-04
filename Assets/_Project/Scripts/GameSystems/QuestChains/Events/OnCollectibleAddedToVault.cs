using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class OnCollectibleAddedToVault : OnboardingEvent
    {
        [SerializeField]
        private Collectible collectible;

        public override string Description =>
            "Triggers when the player adds a particular collectible to their vault. Will also trigger if that collectible " +
            "is already in the vault. If collectible is null, will trigger when any collectible is added to the vault.";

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

            var newItems = newValue.Collectibles
                .Except(oldValue.Collectibles, new VaultCollectible.IdComparer())
                .ToList();

            if (newItems.Any())
            {
                CheckVault(newValue, newItems);
            }
        }

        private void CheckVault(VaultState vaultState, List<VaultCollectible> newItemsAdded)
        {
            if (collectible == null)
            {
                TriggerEvent();
                return;
            }

            var collectiblesToCheck = newItemsAdded ?? vaultState.Collectibles;
            foreach (var c in collectiblesToCheck)
            {
                if (c.Id == collectible.id)
                {
                    TriggerEvent();
                    break;
                }
            }
        }
    }
}