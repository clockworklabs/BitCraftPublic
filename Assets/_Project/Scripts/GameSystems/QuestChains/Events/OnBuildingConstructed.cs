using System.Collections;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class OnBuildingConstructed : OnboardingEvent
    {
        public override string Description =>
            "Triggers when the player has constructs a particular building, or any building.";

        [SerializeField, HideLabel, HorizontalGroup(120), ToggleButtons("Any building", "Specific Building", true)]
        private bool anyBuilding;

        [SerializeField, HorizontalGroup, HideLabel, HideIf(nameof(anyBuilding))]
        private Building building;

        public int BuildingId => !anyBuilding && building != null ? building.id : 0;

        public override void Activate()
        {
            base.Activate();
            SpacetimeService.conn.Db.BuildingState.OnInsert += OnBuildingInserted;
        }

        public override void Deactivate()
        {
            base.Deactivate();
            SpacetimeService.conn.Db.BuildingState.OnInsert -= OnBuildingInserted;
        }

        private void OnBuildingInserted(EventContext dbEvent, BuildingState insertedValue)
        {
            if (insertedValue.ConstructedByPlayerEntityId != Player.LocalEntityId)
            {
                return;
            }

            if (anyBuilding || insertedValue.Description.Id == building.id)
            {
                TriggerEvent();
            }
        }
    }
}