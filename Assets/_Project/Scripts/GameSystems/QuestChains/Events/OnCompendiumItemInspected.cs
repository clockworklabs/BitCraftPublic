using System;
using BitCraft.StaticData;
using BitCraft.UI.Randy;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class OnCompendiumItemInspected : OnboardingEvent
    {
        public override string Description =>
            "Triggers when the player inspects a particular item in the compendium, and then closes the compendium.";

        [SerializeField]
        private CompendiumModal.EntityType entityType;

        [SerializeField, ShowIf(nameof(entityType), CompendiumModal.EntityType.Item)]
        private Item item;

        [SerializeField, ShowIf(nameof(entityType), CompendiumModal.EntityType.Cargo)]
        private Cargo cargo;

        [SerializeField, ShowIf(nameof(entityType), CompendiumModal.EntityType.Creature)]
        private Enemy creature;

        [SerializeField, ShowIf(nameof(entityType), CompendiumModal.EntityType.Resource)]
        private Resource resource;

        [SerializeField, ShowIf(nameof(entityType), CompendiumModal.EntityType.Building)]
        private Building building;

        [SerializeField, ShowIf(nameof(entityType), CompendiumModal.EntityType.Collectible)]
        private Collectible collectible;

        private bool _inspectionComplete;

        public override void Activate()
        {
            base.Activate();
            UIState.OnModalsStateChanged += OnWindowsChange;
            CompendiumModal.OnEntitySelected += OnEntityInspected;
        }

        public override void Deactivate()
        {
            base.Deactivate();
            UIState.OnModalsStateChanged -= OnWindowsChange;
            CompendiumModal.OnEntitySelected -= OnEntityInspected;
        }

        private void OnWindowsChange()
        {
            if (!_inspectionComplete || UIState.IsOpen(ModalType.Compendium))
            {
                return;
            }

            TriggerEvent();
        }

        private void OnEntityInspected(int id, CompendiumModal.EntityType entityType)
        {
            if (entityType != this.entityType || _inspectionComplete)
            {
                return;
            }

            switch (entityType)
            {
                case CompendiumModal.EntityType.Item:
                    _inspectionComplete = id == item.id;
                    break;
                case CompendiumModal.EntityType.Cargo:
                    _inspectionComplete = id == cargo.id;
                    break;
                case CompendiumModal.EntityType.Creature:
                    _inspectionComplete = id == creature.id;
                    break;
                case CompendiumModal.EntityType.Resource:
                    _inspectionComplete = id == resource.id;
                    break;
                case CompendiumModal.EntityType.Building:
                    _inspectionComplete = id == building.id;
                    break;
                case CompendiumModal.EntityType.Collectible:
                    _inspectionComplete = id == collectible.id;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(entityType), entityType, null);
            }
        }
    }
}