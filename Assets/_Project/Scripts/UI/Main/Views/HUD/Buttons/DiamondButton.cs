using System;
using BitCraft.Onboarding.New;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class HUD
    {
        public partial class DiamondButton : RishElement<DiamondButtonProps, DiamondButtonState>, IMountingListener, IPropsListener
        {
            public enum VisualState { Normal, Hovered, Pressed, Disabled }

            void IMountingListener.ElementDidMount()
            {
                CameraController.Instance.OnMap += SetShowingMap;
            }
            void IMountingListener.ElementWillUnmount()
            {
                CameraController.Instance.OnMap -= SetShowingMap;
                OnboardingFeatures.OnFeatureEnabled -= OnboardingFeatures_OnFeatureEnabled;
            }

            void IPropsListener.PropsDidChange()
            {
                if (!Props.requiredOnboardingFeature.HasValue)
                {
                    return;
                }

                var isEnabled = OnboardingFeatures.IsEnabled(Props.requiredOnboardingFeature.Value);
                SetIsHidden(!isEnabled);

                if (!isEnabled)
                {
                    OnboardingFeatures.OnFeatureEnabled += OnboardingFeatures_OnFeatureEnabled;
                }
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                if (State.isHidden || (State.showingMap && !Props.showInMap)) return Element.Null;

                var button = AbstractButton.Create(
                    isDisabled: Props.disabled,
                    action: OnAction,
                    normal: DiamondButtonContent.Create(icon: Props.icon, visualState: VisualState.Normal, pipCounter: Props.pipCounter),
                    hovered: DiamondButtonContent.Create(icon: Props.icon, visualState: VisualState.Hovered, pipCounter: Props.pipCounter),
                    pressed: DiamondButtonContent.Create(icon: Props.icon, visualState: VisualState.Pressed, pipCounter: Props.pipCounter),
                    disabled: DiamondButtonContent.Create(icon: Props.icon, visualState: VisualState.Disabled, pipCounter: Props.pipCounter));

                return !Props.tooltipTitle.IsEmpty
                    ? SimpleTooltip.Create(
                        content: button,
                        text: Props.tooltipTitle)
                    : button;
            }

            private void OnboardingFeatures_OnFeatureEnabled(OnboardingFeatures.Feature feature)
            {
                if (!Props.requiredOnboardingFeature.HasValue || Props.requiredOnboardingFeature.Value != feature)
                {
                    return;
                }

                SetIsHidden(false);
                OnboardingFeatures.OnFeatureEnabled -= OnboardingFeatures_OnFeatureEnabled;
            }

            private void OnAction() => Props.action?.Invoke();
        }

        [RishValueType]
        public struct DiamondButtonProps
        {
            public bool showInMap;
            public bool disabled;
            public RishString icon;
            public RishString tooltipTitle;
            public int pipCounter;
            public OnboardingFeatures.Feature? requiredOnboardingFeature;

            [IgnoreComparison]
            public Action action;
        }

        [RishValueType]
        public struct DiamondButtonState
        {
            public bool showingMap;
            public bool isHidden;
        }
    }
}