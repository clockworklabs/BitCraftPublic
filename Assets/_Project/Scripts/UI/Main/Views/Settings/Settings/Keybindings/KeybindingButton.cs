using System;
using RishUI;
using RishUI.MemoryManagement;
using UnityEngine.InputSystem;

namespace BitCraft.UI.Randy
{
    public partial class SettingsContent
    {
        public partial class KeybindingButton : RishElement<KeybindingButtonProps, KeybindingButtonState>, IPropsListener
        {
            private InputAction _inputAction;

            void IPropsListener.PropsDidChange()
            {
                _inputAction = HotkeysActions.Controls.FindAction(Props.inputActionId.ToString());
                UserPrefs.KeybindingChanged += UserPrefs_OnKeybindingChanged;

                SetupBindingDisplayString();
                SetupHasConflicts();
            }
            void IPropsListener.PropsWillChange()
            {
                UserPrefs.KeybindingChanged -= UserPrefs_OnKeybindingChanged;
            }

            protected override Element Render() => SmallButton.Create(
                className: new ClassName
                {
                    "settings-keybinding-button",
                    State.hasConflicts ? "text-red" : string.Empty
                },
                label: State.bindingDisplayString,
                action: OnRebindButtonClicked);

            private void SetupBindingDisplayString()
            {
                SetBindingDisplayString(InputActionUtils.GetBindingDisplayString(_inputAction, Props.bindingIndex));
            }

            private void SetupHasConflicts() => SetHasConflicts(!string.IsNullOrEmpty(KeybindingsScreen.GetConflictingInputActionName(_inputAction, Props.bindingIndex, State.bindingDisplayString)));

            private void UserPrefs_OnKeybindingChanged(InputAction inputAction)
            {
                if (inputAction == _inputAction)
                {
                    SetupBindingDisplayString();
                }

                SetupHasConflicts();
            }

            private void OnRebindButtonClicked()
            {
                using (ManagedContext.New())
                {
                    Props.onOverlay?.Invoke(new ModalOverlay
                    {
                        border = RTLDetails.Balanced(),
                        content = RebindOverlay.Create(
                            inputActionId: Props.inputActionId,
                            bindingIndex: Props.bindingIndex,
                            inputActionName: Props.inputActionName,
                            bindingDisplayString: State.bindingDisplayString,
                            onClose: OnBindingOverlayClosed)
                    });
                }
            }

            private void OnBindingOverlayClosed(bool success)
            {
                if (success)
                {
                    SetupBindingDisplayString();
                    SetupHasConflicts();
                }

                Props.onOverlay?.Invoke(default);
            }
        }

        [RishValueType]
        public struct KeybindingButtonProps
        {
            public Guid inputActionId;
            public int bindingIndex;
            public RishString inputActionName;

            [IgnoreComparison]
            public Action<ModalOverlay> onOverlay;
        }

        [RishValueType]
        public struct KeybindingButtonState
        {
            public RishString bindingDisplayString;
            public bool hasConflicts;
        }
    }
}