using System;
using BitCraft.Onboarding.New;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class OnboardingControlSchemeModal : RishElement<NoProps, OnboardingControlSchemeModalState>, IMountingListener
    {
        public const string Text = "Choose your movement control scheme. Note that these settings can be changed at any time in " +
                                   "the keybindings section of the options menu.";

        void IMountingListener.ElementDidMount()
        {
            ShowControlSchemeChoice.OnShowRequested += ShowHint;
            ShowControlSchemeChoice.OnHideRequested += HideRequested;

            if (ShowControlSchemeChoice.IsActive)
            {
                ShowHint();
            }
        }

        void IMountingListener.ElementWillUnmount()
        {
            ShowControlSchemeChoice.OnShowRequested -= ShowHint;
            ShowControlSchemeChoice.OnHideRequested -= HideRequested;
        }

        protected override Element Render() => Modal.Create(
            name: "onboarding-hint",
            size: Modal.Size.LG,
            guid: (ulong)ModalType.OnboardingControlScheme,
            open: State.showing,
            title: "Control Scheme",
            alwaysOnTop: true,
            content: Content.Create(CloseClicked),
            closeAction: CloseClicked);

        private void ShowHint()
        {
            SetShowing(true);
        }

        private void CloseClicked()
        {
            SetShowing(false);
            ShowControlSchemeChoice.NotifyChoiceMade();
        }

        private void HideRequested()
        {
            SetShowing(false);
        }

        private partial class Content : RishElement<OnboardingControlSchemeModalProps>
        {
            protected override Element Render()
            {
                return VStack.Create(
                    gap: 3,
                    children: new Children
                    {
                        P.Create(className: "text-center", text: Text, enableRichText: true),
                        LargeButton.Create(label: "Click-to-Move (Default)", action: ClickToMoveSelected),
                        LargeButton.Create(label: "WASD to Move", action: WasdSelected),
                        // LargeButton.Create(label: "Keep Custom Controls", action: () => Props.OnChoiceMade?.Invoke(), type: LargeButton.Type.Secondary),
                    });
            }

            private void ClickToMoveSelected()
            {
                SettingsContent.KeybindingsScreen.SetControlScheme(SettingsContent.ControlSchemeOverlay.ControlScheme.LeftClickToMove);
                Props.OnChoiceMade?.Invoke();
            }

            private void WasdSelected()
            {
                SettingsContent.KeybindingsScreen.SetControlScheme(SettingsContent.ControlSchemeOverlay.ControlScheme.WASD);
                Props.OnChoiceMade?.Invoke();
            }
        }

        [RishValueType]
        public struct OnboardingControlSchemeModalProps
        {
            [IgnoreComparison]
            public Action OnChoiceMade;
        }
    }

    [RishValueType]
    public struct OnboardingControlSchemeModalState
    {
        public bool showing;
    }
}