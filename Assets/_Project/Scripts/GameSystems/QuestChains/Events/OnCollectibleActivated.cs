using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using FMOD;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class OnCollectibleActivated : OnboardingEvent
    {
        public enum Mode
        {
            Single,
            Any,
            All
        }

        [SerializeField]
        private Mode mode;

        [SerializeField, ShowIf(nameof(mode), Mode.Single)]
        private Collectible collectible;

        [SerializeField, HideIf(nameof(mode), Mode.Single)]
        private List<Collectible> collectibles;

        public override string Description =>
            "Triggers when the player activates a particular collectible, this can be putting on an item of clothing, " +
            "or deploying a deployable. If collectible is null, then triggers when anything is activated. Will also trigger " +
            "if the chosen collectible is already active.";

        public override void Activate()
        {
            base.Activate();
            SpacetimeService.conn.Db.VaultState.OnUpdate += VaultStateOnUpdate;
            if (collectible != null)
            {
                CheckVault(VaultState.Get(Player.LocalEntityId));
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

            CheckVault(newValue);
        }

        private void CheckVault(VaultState vaultState)
        {
            if (collectible == null && mode == Mode.Single)
            {
                TriggerEvent();
                return;
            }

            switch (mode)
            {
                case Mode.Single:
                    if (vaultState.Collectibles.Any(c => c.Id == collectible.id && c.Activated))
                    {
                        TriggerEvent();
                    }

                    break;

                case Mode.Any:
                    if (vaultState.Collectibles.Any(activeColl => activeColl.Activated
                                                                  && collectibles.Any(c => c.id == activeColl.Id)))
                    {
                        TriggerEvent();
                    }

                    break;

                case Mode.All:
                    if (collectibles.All(c =>
                            vaultState.Collectibles.Any(activeColl => activeColl.Id == c.id && activeColl.Activated)))
                    {
                        TriggerEvent();
                    }

                    break;

                default:
                    throw new ArgumentOutOfRangeException();
            }
        }
    }
}