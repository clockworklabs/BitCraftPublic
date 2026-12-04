using System;
using System.Linq;
using BitCraft.Onboarding.New;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class OptionsModal
    {
        private partial class OptionsMainPage : RishElement<OptionsMainPageProps>
        {
            protected override Element Render()
            {
                var isInOnboarding = !SpacetimeService.conn.Db.QuestChainState.PlayerEntityId
                    .Filter(Player.LocalEntityId)
                    .FirstOrDefault(qcs => qcs.QuestChainDescId == 1)?.Completed ?? false;

                var settingsButtonsStack = VStack.Create(
                    className: "py-2",
                    gap: 2,
                    children: new Children
                    {
                        SmallButton.Create(action: ToPageSettings, label: "Settings" ),
#if !BITCRAFT_PRODUCTION
                        isInOnboarding ? SmallButton.Create(action: OnboardingStuckDetector.ShowPopup, label: "Skip Tutorial") : Element.Null, 
#endif
                        SmallButton.Create(action: ToPageReportBug, label: "BitCraft Help Center" ),
                        SmallButton.Create(action: ToggleScreenshotMode, label: "Screenshot Mode" ),
                        SmallButton.Create(action: BackgroundModeManager.Enable, label: "Background Mode" ),
                        #if !BITCRAFT_PRODUCTION
                        CheatModes.IsGameMaster ? SmallButton.Create(action: ToggleFlyoverMode, label: "Flyover Mode") : Element.Null,
                        #endif
                    }
                );

                var divider = RTL.Create(size: RTL.Size.S400, details: 2);

                var logoutButtonsStack = VStack.Create(
                    gap: 2,
                    children: new Children
                    {
                        LargeButton.Create(type: LargeButton.Type.Primary, action: OnLogoutButtonClicked, label: "Logout" ),
                        LargeButton.Create(type: LargeButton.Type.Primary, action: OnExitToDesktopButtonClicked, label: "Exit to Desktop" ),
                    }
                );

                return VStack.Create(
                    gap: 3,
                    children: new Children
                    {
                        settingsButtonsStack,
                        divider,
                        logoutButtonsStack
                    });
            }

            private void ToPageSettings() => Props.toPage?.Invoke(Page.Settings);

            private void ToPageOnboarding() => Props.toPage?.Invoke(Page.Onboarding);

            private void ToPageReportBug()
            {
                HelpshiftManager.OpenSupportPage(true);
            }

            private void ToggleScreenshotMode()
            {
                CameraManager.SetCameraMode(CameraManager.C_CameraMode.Screenshot);
            }

            private void ToggleFlyoverMode()
            {
                CameraManager.SetCameraMode(CameraManager.C_CameraMode.Flyover);
            }

            private void OnLogoutButtonClicked()
            {
                using (ManagedContext.New())
                {
                    Props.onOverlay?.Invoke(new ModalOverlay
                    {
                        content = SettingsLogoutInsetOverlay.Create(
                            title: "Are you sure?",
                            body: "Are you sure you want to log out of BitCraft?",
                            confirmButtonLabel: "Logout",
                            cancelButtonLabel: "Cancel",
                            onConfirm: GameInitializer.Shared.DisconnectToTitleScreen,
                            onCancel: HideOverlay),
                        border = RTLDetails.Balanced()
                    });
                }
            }

            private void OnExitToDesktopButtonClicked()
            {
                using (ManagedContext.New())
                {
                    Props.onOverlay?.Invoke(new ModalOverlay
                    {
                        content = SettingsLogoutInsetOverlay.Create(
                            title: "Are you sure?",
                            body: "Are you sure you want to exit BitCraft?",
                            confirmButtonLabel: "Exit To Desktop",
                            cancelButtonLabel: "Cancel",
                            onConfirm: GameInitializer.Shared.Quit,
                            onCancel: HideOverlay),
                        border = RTLDetails.Balanced()
                    });
                }
            }

            private void HideOverlay() => Props.onOverlay?.Invoke(Element.Null);
        }

        [RishValueType]
        public struct OptionsMainPageProps
        {
            [IgnoreComparison]
            public Action<Page> toPage;

            [IgnoreComparison]
            public Action<ModalOverlay> onOverlay;
        }
    }
}