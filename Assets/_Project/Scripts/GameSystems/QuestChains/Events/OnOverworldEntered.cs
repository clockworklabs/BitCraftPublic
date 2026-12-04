using System.Collections.Generic;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class OnOverworldEntered : OnboardingEvent
    {
        public override string Description =>
            "Triggers when the player changes dimension from an interior to the overworld.";

        public override void Activate()
        {
            base.Activate();
            Dimensions.OnAfterDimensionChanged += OnDimensionChanged;
        }

        public override void Deactivate()
        {
            base.Deactivate();
            Dimensions.OnAfterDimensionChanged -= OnDimensionChanged;
        }

        private void OnDimensionChanged(DimensionDescriptionState sourceDimension,
            DimensionDescriptionState targetDimension)
        {
            if (sourceDimension.DimensionId == Dimensions.OVERWORLD || targetDimension.DimensionId != Dimensions.OVERWORLD)
            {
                return;
            }

            TriggerEvent();
        }
    }
}