using System;
using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Onboarding.New
{
    public static class OnboardingFeatures
    {
        public enum Feature
        {
            OptionsMenu,
            Extract,
            Inventory,
            Build,
            Craft,
            Map,
            Teleport,
            Combat,
            SkillsWindow,
            CharacterWindow,
            CompendiumWindow,
            Sprint,
            ResetCamera,
            Eat,
            Read,
            Rest,
            Chat,
            Claims,
            MainHUD,
            ActionBar,
            AdvancedActions,
            TradeFinderWindow,
        }

        public static Dictionary<Feature, bool> FeaturesEnabled;
        public static event Action<Feature> OnFeatureEnabled;

        public static void Init()
        {
            FeaturesEnabled = Enum.GetValues(typeof(Feature)).Cast<Feature>()
                .ToDictionary(feature => feature, feature => false);
        }

        public static void SetEnabled(Feature feature, bool enabled)
        {
            bool oldState = FeaturesEnabled[feature];
            FeaturesEnabled[feature] = enabled;

            if (oldState != enabled && enabled)
            {
                OnFeatureEnabled?.Invoke(feature);
            }
        }

        public static bool IsEnabled(Feature feature)
        {
            return FeaturesEnabled?[feature] ?? false;
        }

        public static void SetAllFeaturesEnabled(bool enabled)
        {
            foreach (var feature in Enum.GetValues(typeof(Feature)).Cast<Feature>())
            {
                SetEnabled(feature, enabled);
            }
        }
    }
}