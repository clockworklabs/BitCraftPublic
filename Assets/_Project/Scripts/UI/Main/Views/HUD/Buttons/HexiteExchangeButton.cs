using BitCraft.Onboarding.New;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;
using UnityEngine.InputSystem;

namespace BitCraft.UI.Randy
{
    public partial class HUD
    {
        public partial class HexiteExchangeButton : RishElement<NoProps, HexiteExchangeButtonState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                UserPrefs.KeybindingChanged += UserPrefs_OnKeybindingChanged;
            }
            void IMountingListener.ElementWillUnmount()
            {
                UserPrefs.KeybindingChanged -= UserPrefs_OnKeybindingChanged;
            }

            void IPropsListener.PropsDidChange()
            {
                SetupHotkey(HotkeysActions.Hotkeys.HexiteExchange);
            }
            void IPropsListener.PropsWillChange() { }
            
            protected override Element Render() => SquareButton.Create(
                icon: SimplifiedIcons.HexiteExchange,
                tooltipTitle: "Hexite Exchange",
                tooltipText: State.hotkey,
                requiredOnboardingFeature: OnboardingFeatures.Feature.TradeFinderWindow,
                action: Sappy.DoAction);

            [SapTarget]
            private void DoAction()
            {
                using (ManagedContext.New())
                {
                    FullScreenContext.Show(HexiteExchange.Create());
                }
            }

            private void UserPrefs_OnKeybindingChanged(InputAction inputAction)
            {
                if (inputAction != HotkeysActions.Hotkeys.HexiteExchange) return;
                SetupHotkey(inputAction);
            }

            private void SetupHotkey(InputAction inputAction) => SetHotkey(InputActionUtils.GetIconDisplayString(inputAction));
        }

        [RishValueType]
        public struct HexiteExchangeButtonProps
        {
        }

        [RishValueType]
        public struct HexiteExchangeButtonState
        {
            public RishString hotkey;
        }
    }
}