using System;
using BitCraft.Onboarding.New;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;
using UnityEngine.InputSystem;

namespace BitCraft.UI.Randy
{
    public partial class HUD
    {
        public partial class HotkeyHUDButton : RishElement<HotkeyHUDButtonProps, HotkeyHUDButtonState>, IMountingListener, IPropsListener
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
                SetupHotkey(Props.modal.GetModalInputAction());
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => SquareButton.Create(
                showInMap: Props.showInMap,
                disabled: Props.disabled,
                icon: Props.modal.GetIcon(),
                tooltipTitle: Props.modal.GetTitle(),
                tooltipText: State.hotkey,
                pipCounter: Props.pipCounter,
                requiredOnboardingFeature: Props.requiredOnboardingFeature,
                showDivider: Props.showDivider,
                action: SappyProps.Action);

            private void UserPrefs_OnKeybindingChanged(InputAction inputAction)
            {
                if (inputAction == Props.modal.GetModalInputAction())
                {
                    SetupHotkey(inputAction);
                }
            }

            private void SetupHotkey(InputAction inputAction) => SetHotkey(InputActionUtils.GetIconDisplayString(inputAction));
        }

        [RishValueType]
        public struct HotkeyHUDButtonProps
        {
            public bool showInMap;
            public bool disabled;
            public ModalType modal;
            public int pipCounter;
            public OnboardingFeatures.Feature? requiredOnboardingFeature;
            public bool showDivider;

            [IgnoreComparison]
            public Action action;
        }

        [RishValueType]
        public struct HotkeyHUDButtonState
        {
            public RishString hotkey;
        }
    }
}