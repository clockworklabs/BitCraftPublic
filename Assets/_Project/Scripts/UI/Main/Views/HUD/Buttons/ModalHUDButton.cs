using BitCraft.Onboarding.New;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class HUD
    {
        public partial class ModalHUDButton : RishElement<ModalHUDButtonProps>
        {
            protected override Element Render() => HotkeyHUDButton.Create(
                showInMap: Props.modal.AvailableInMap(),
                disabled: Props.disabled,
                modal: Props.modal,
                pipCounter: Props.pipCounter,
                requiredOnboardingFeature: Props.requiredOnboardingFeature,
                showDivider: Props.showDivider,
                action: Sappy.OnAction);

            [SapTarget]
            private void OnAction()
            {
                if (Props.modalProps != null && !UIState.IsOpen(Props.modal))
                {
                    UIState.Open(Props.modal, Props.modalProps);
                }
                else
                {
                    UIState.Toggle(Props.modal);
                }
            }
        }

        [RishValueType]
        public struct ModalHUDButtonProps
        {
            public bool disabled;
            public ModalType modal;
            public int pipCounter;
            public OnboardingFeatures.Feature? requiredOnboardingFeature;
            public object modalProps;
            public bool showDivider;
        }
    }
}