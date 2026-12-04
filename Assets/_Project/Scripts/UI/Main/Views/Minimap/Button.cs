using System;
using BitCraft.Onboarding.New;
using RishUI;
using Roots;
using Sappy;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class MinimapArea
    {
        public partial class Button : RishElement<ButtonProps, ButtonState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                CameraController.Instance.OnMap += SappyState.SetShowingMap;
            }
            void IMountingListener.ElementWillUnmount()
            {
                CameraController.Instance.OnMap -= SappyState.SetShowingMap;
                OnboardingFeatures.OnFeatureEnabled -= Sappy.OnboardingFeatures_OnFeatureEnabled;
            }

            void IPropsListener.PropsDidChange()
            {
                if (!Props.requiredOnboardingFeature.HasValue) return;

                var isEnabled = OnboardingFeatures.IsEnabled(Props.requiredOnboardingFeature.Value);
                SetDisabled(!isEnabled);

                if (!isEnabled)
                {
                    OnboardingFeatures.OnFeatureEnabled += Sappy.OnboardingFeatures_OnFeatureEnabled;
                }
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                var btn = SmallButton.Create(
                    action: SappyProps.Action,
                    icon: Props.icon,
                    disabled: Props.disabled || State.disabled,
                    context: UIContext.HUD,
                    defaultVisualState: Props.active ? SmallButton.VisualState.Pressed : SmallButton.VisualState.Normal,
                    type: SmallButton.Type.Secondary);
                
                return SimpleTooltip.Create(
                    text: State.disabled ? "Feature Locked" : Props.tooltip,
                    anchor: Props.tooltipAnchor,
                    content: Props.hidden
                        ? Div.Create(
                            style: new Style { visibility = Visibility.Hidden },
                            children: btn)
                        : btn);
            }

            [SapTarget]
            private void OnboardingFeatures_OnFeatureEnabled(OnboardingFeatures.Feature feature)
            {
                if (!Props.requiredOnboardingFeature.HasValue || Props.requiredOnboardingFeature.Value != feature)
                {
                    return;
                }

                SetDisabled(false);
                OnboardingFeatures.OnFeatureEnabled -= Sappy.OnboardingFeatures_OnFeatureEnabled;
            }
        }

        [RishValueType]
        public struct ButtonProps
        {
            public RishString tooltip;
            public bool disabled;
            public RishString icon;
            public Action action;
            
            public TooltipAnchor tooltipAnchor;
            
            public bool active;
            public bool hidden;
            
            public OnboardingFeatures.Feature? requiredOnboardingFeature;
        }

        [RishValueType]
        public struct ButtonState
        {
            public bool showingMap;
            public bool disabled;
        }
    }
}