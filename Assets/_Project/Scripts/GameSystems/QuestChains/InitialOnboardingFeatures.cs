using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

#if UNITY_EDITOR
#endif
#if UNITY_EDITOR && ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor;
#endif

namespace BitCraft.Onboarding.New
{
    public class InitialOnboardingFeatures : ScriptableObject
    {
        public List<OnboardingFeatures.Feature> alwaysActiveFeatures;
    }
}