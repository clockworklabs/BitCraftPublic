using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.StaticData;
using BitCraft.UI.Randy;
using Sirenix.OdinInspector;
using UnityEngine;
using Random = UnityEngine.Random;

namespace BitCraft.Onboarding.New
{
    public class Quest : ScriptableObject
    {
        public event Action OnTaskComplete;

        public OnboardingRichTextbox questTaskPrefix;

        public List<OnboardingQuestTask> tasks;

        public OnboardingRichTextbox questTaskSuffix;

        [SerializeReference, FoldoutGroup("Tracking"), InlineProperty]
        public OnboardingQuestTracker tracker;

        [SerializeField, FoldoutGroup("Tracking"), ShowIf("@this.tracker != null"), LabelWidth(350)]
        private bool showAlternateDescriptionIfTrackerCantFindTarget;

        [InlineProperty, SerializeField, FoldoutGroup("Tracking")]
        [ShowIf("@this.tracker != null && this.showAlternateDescriptionIfTrackerCantFindTarget")]
        private OnboardingRichTextbox alternateDescription;

        // Order + Collection are being kept for legacy reasons - helps with ordering in the onboarding window.
        [HideInInspector]
        public int Order;
        [field: SerializeField, HideInInspector]
        public string Collection { get; private set; }

        public string OverrideDescription
        {
            get
            {
                if (tracker is { HasTarget: false } && showAlternateDescriptionIfTrackerCantFindTarget)
                {
                    return alternateDescription.GetParsedText();
                }

                return null;
            }
        }
        public string GetListLabelName => $"{name}";
    }
}