using System.Collections.Generic;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class OnInteriorEntered : OnboardingEvent
    {
        [SerializeField]
        private InteriorInstance interiorInstance;

        public override string Description =>
            "Triggers when the player enters a particular interior instance. Leave null " +
            "to trigger whenever the player enters any interior.";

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
            if (targetDimension == null || targetDimension.DimensionId == Dimensions.OVERWORLD)
            {
                return;
            }

            if (interiorInstance == null)
            {
                TriggerEvent();
                return;
            }

            if (targetDimension.InteriorInstanceId == interiorInstance.id)
            {
                TriggerEvent();
            }
        }
    }
}