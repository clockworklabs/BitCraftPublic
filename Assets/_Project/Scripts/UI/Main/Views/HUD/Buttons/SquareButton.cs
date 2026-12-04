using System;
using BitCraft.Onboarding.New;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class HUD
    {
        public partial class SquareButton : RishElement<SquareButtonProps, SquareButtonState>, IMountingListener, IPropsListener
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
                    action: SappyProps.Action,
                    normal: SquareButtonContent.Create(icon: Props.icon, visualState: VisualState.Normal, pipCounter: Props.pipCounter),
                    hovered: SquareButtonContent.Create(icon: Props.icon, visualState: VisualState.Hovered, pipCounter: Props.pipCounter),
                    pressed: SquareButtonContent.Create(icon: Props.icon, visualState: VisualState.Pressed, pipCounter: Props.pipCounter),
                    disabled: SquareButtonContent.Create(icon: Props.icon, visualState: VisualState.Disabled, pipCounter: Props.pipCounter));

                var content = Props.showDivider
                    ? HStack.Create(children: new Children
                    {
                        button,
                        Divider.Create()
                    })
                    : button;

                return !Props.tooltipTitle.IsEmpty || !Props.tooltipText.IsEmpty
                    ? SimpleTooltip.Create(
                        content: content,
                        horizontalStack: true,
                        title: Props.tooltipTitle,
                        text: Props.tooltipText)
                    : content;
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
        }

        [RishValueType]
        public struct SquareButtonProps
        {
            public bool showInMap;
            public bool disabled;
            public RishString icon;
            public RishString tooltipTitle;
            public RishString tooltipText;
            public int pipCounter;
            public OnboardingFeatures.Feature? requiredOnboardingFeature;
            public bool showDivider;

            [IgnoreComparison]
            public Action action;
        }

        [RishValueType]
        public struct SquareButtonState
        {
            public bool showingMap;
            public bool isHidden;
        }
    }
}