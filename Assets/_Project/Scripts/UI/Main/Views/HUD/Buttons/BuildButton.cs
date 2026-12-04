using BitCraft.Onboarding.New;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class HUD
    {
        private partial class BuildButton : RishElement
        {
            protected override Element Render() => HotkeyHUDButton.Create(
                modal: ModalType.Build,
                requiredOnboardingFeature: OnboardingFeatures.Feature.Build,
                showDivider: true,
                action: OnAction);

            private static void OnAction() => ConstructionController.EnterConstructionMode();
        }
    }
}