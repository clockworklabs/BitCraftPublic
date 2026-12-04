using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using BitCraft.StaticData;
using Sirenix.OdinInspector;
using UnityEngine;
using Random = UnityEngine.Random;

namespace BitCraft.Onboarding.New
{
    public class ActionSequence : ScriptableObject
    {
        [InlineProperty]
        public OnboardingRichTextbox description;

        [SerializeReference, LabelText("Actions"), ListDrawerSettings(DefaultExpandedState = true)]
        public List<AtomicAction> onboardingActions = new();

        public List<OnboardingFeatures.Feature> featuresToEnableWhenComplete = new();

        // Order + Collection are being kept for legacy reasons - helps with ordering in the onboarding window.
        [HideInInspector]
        public int Order;

        [field: SerializeField, HideInInspector]
        public string Collection { get; private set; }

        public void EnableFeatures()
        {
            if (featuresToEnableWhenComplete == null)
            {
                return;
            }

            foreach (var feature in featuresToEnableWhenComplete)
            {
                OnboardingFeatures.SetEnabled(feature, true);
            }
        }
    }
}