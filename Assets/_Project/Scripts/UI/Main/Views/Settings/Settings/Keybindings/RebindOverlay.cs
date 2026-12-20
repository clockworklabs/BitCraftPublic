using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using RishUI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;

namespace BitCraft.UI.Randy
{
    public partial class SettingsContent
    {
        public partial class RebindOverlay : RishElement<RebindOverlayProps, RebindOverlayState>, IPropsListener, IObserver<InputEventPtr>
        {
            private readonly List<InputControl> _pressedControls = new();
            private InputAction _inputAction;
            private IDisposable _subscription;
            private bool _ignoreClick;

            void IPropsListener.PropsDidChange()
            {
                _pressedControls.Clear();
                _inputAction = HotkeysActions.Controls.FindAction(Props.inputActionId.ToString());
                _subscription = InputSystem.onEvent.Subscribe(this);

                SetupDefaultBindingDisplayString();
                SetBindingDisplayString(Props.bindingDisplayString);
                SetupMaxModifiers();
                SetupConflictingInputActionName();
                AbstractButton.OnHovered += AbstractButton_OnHovered;
                AbstractButton.OnHoverEnded += AbstractButton_OnHoverEnded;
            }

            void IPropsListener.PropsWillChange()
            {
                _subscription.Dispose();
                AbstractButton.OnHovered -= AbstractButton_OnHovered;
                AbstractButton.OnHoverEnded -= AbstractButton_OnHoverEnded;
            }

            void IObserver<InputEventPtr>.OnCompleted()
            {
            }

            void IObserver<InputEventPtr>.OnError(Exception error)
            {
            }

            void IObserver<InputEventPtr>.OnNext(InputEventPtr inputEventPtr)
            {
                if (!Application.isFocused)
                {
                    return;
                }

                var eventType = inputEventPtr.type;
                if (eventType != StateEvent.Type && eventType != DeltaStateEvent.Type)
                {
                    return;
                }

                var hasChanged = false;

                foreach (var changedControl in inputEventPtr.EnumerateChangedControls().Where(changedControl => changedControl is ButtonControl))
                {
                    if (changedControl.path == "/Keyboard/escape" ||
                        (_ignoreClick && changedControl.path == "/Mouse/leftButton"))
                    {
                        continue;
                    }

                    if (changedControl.IsPressed())
                    {
                        if (RemovePressedControl(changedControl))
                        {
                            hasChanged = true;
                        }
                    }
                    else if (AddPressedControl(changedControl))
                    {
                        hasChanged = true;
                    }
                }

                if (hasChanged)
                {
                    UpdateBindingDisplayString();
                }
            }

            protected override Element Render() => VStack.Create(
                className: new ClassName
                {
                    "settings-overlay",
                    "align-items-center",
                },
                gap: 3,
                children: new Children
                {
                    H5.Create(text: "Change keybinding"),
                    HStack.Create(
                        gap: 1,
                        children: new Children
                        {
                            P.Create(text: $" {{0}}:|~{Props.inputActionName}"),
                            P.Create(
                                className: Props.bindingDisplayString == State.bindingDisplayString ? "text-fog" : string.Empty,
                                text: State.bindingDisplayString)
                        }),
                    HStack.Create(
                        gap: 2,
                        children: new Children
                        {
                            SmallButton.Create(
                                type: SmallButton.Type.Secondary,
                                label: "Reset to defaults",
                                disabled: State.bindingDisplayString == State.defaultBindingDisplayString,
                                action: OnResetToDefaultsButtonClicked),
                            SmallButton.Create(
                                type: SmallButton.Type.Secondary,
                                label: "Unbind",
                                disabled: State.bindingDisplayString.IsEmpty,
                                action: OnUnbindButtonClicked)
                        }),
                    !State.conflictingInputActionName.IsEmpty
                        ? P.Create(
                            className: "text-red",
                            text: $"Already in use by '{{0}}'|~{State.conflictingInputActionName}")
                        : Element.Null,
                    HStack.Create(
                        className: "w-100",
                        gap: 2,
                        children: new Children
                        {
                            SmallButton.Create(
                                className: "flex-basis-50",
                                label: "Confirm",
                                disabled: Props.bindingDisplayString == State.bindingDisplayString,
                                irreversible: !State.conflictingInputActionName.IsEmpty,
                                action: OnConfirmButtonClicked),
                            SmallButton.Create(
                                className: "flex-basis-50",
                                type: SmallButton.Type.Secondary,
                                label: "Cancel",
                                action: OnCancelButtonClicked)
                        })
                });

            private void AbstractButton_OnHovered(ButtonType type, Rect screenspace) => _ignoreClick = true;

            private void AbstractButton_OnHoverEnded(ButtonType type, Rect screenspace) => _ignoreClick = false;

            private void SetupDefaultBindingDisplayString()
            {
                var overridesAsJson = _inputAction.SaveBindingOverridesAsJson();
                _inputAction.RemoveAllBindingOverrides();
                SetDefaultBindingDisplayString(InputActionUtils.GetBindingDisplayString(_inputAction, Props.bindingIndex));
                _inputAction.LoadBindingOverridesFromJson(overridesAsJson);
            }

            private void SetupMaxModifiers() => SetMaxModifiers(InputActionUtils.GetBindingIndices(_inputAction, Props.bindingIndex).Count(bindingIndex => _inputAction.bindings[bindingIndex].name?.Contains("modifier") ?? false));

            private void SetupConflictingInputActionName() => SetConflictingInputActionName(KeybindingsScreen.GetConflictingInputActionName(_inputAction, Props.bindingIndex, State.bindingDisplayString));

            private void OnResetToDefaultsButtonClicked()
            {
                _pressedControls.Clear();
                SetBindingDisplayString(State.defaultBindingDisplayString);
                SetupConflictingInputActionName();
            }

            private void OnUnbindButtonClicked()
            {
                _pressedControls.Clear();
                SetBindingDisplayString(string.Empty);
                SetConflictingInputActionName(string.Empty);
            }

            private void OnConfirmButtonClicked()
            {
                var bindingIndices = InputActionUtils.GetBindingIndices(_inputAction, Props.bindingIndex).ToArray();

                if (State.bindingDisplayString.IsEmpty)
                {
                    foreach (var bindingIndex in bindingIndices)
                    {
                        _inputAction.ApplyBindingOverride(bindingIndex, string.Empty);
                    }
                }
                else if (State.bindingDisplayString == State.defaultBindingDisplayString)
                {
                    foreach (var bindingIndex in bindingIndices)
                    {
                        _inputAction.RemoveBindingOverride(bindingIndex);
                    }
                }
                else
                {
                    for (var i = 0; i < bindingIndices.Length; i++)
                    {
                        var reversedIndex = _pressedControls.Count - 1 - (i - (bindingIndices.Length - _pressedControls.Count));

                        _inputAction.ApplyBindingOverride(bindingIndices[i], _pressedControls.ElementAtOrDefault(reversedIndex)?.path ?? string.Empty);
                    }
                }

                UserPrefs.SaveInputActionOverrides(_inputAction);
                Props.onClose?.Invoke(true);
            }

            private void OnCancelButtonClicked()
            {
                Props.onClose?.Invoke(false);
            }

            private bool AddPressedControl(InputControl inputControl)
            {
                var isModifier = IsModifier(inputControl);
                if (isModifier && State.maxModifiers == 0)
                {
                    return false;
                }

                var modifierCount = _pressedControls.Count(IsModifier);
                var hadPressedAnyButton = modifierCount != _pressedControls.Count;

                if (hadPressedAnyButton)
                {
                    _pressedControls.Clear();
                    SetConflictingInputActionName(string.Empty);
                }
                else if ((isModifier && modifierCount >= State.maxModifiers) || _pressedControls.Contains(inputControl))
                {
                    return false;
                }

                _pressedControls.Add(inputControl);
                _pressedControls.Sort((a, b) =>
                {
                    var modifierComparison = IsModifier(b).CompareTo(IsModifier(a));
                    return modifierComparison != 0 ? modifierComparison : string.Compare(a.displayName, b.displayName, StringComparison.Ordinal);
                });
                return true;
            }

            private bool RemovePressedControl(InputControl inputControl) => _pressedControls.All(IsModifier) && _pressedControls.Remove(inputControl);

            private void UpdateBindingDisplayString()
            {
                if (_pressedControls.Count == 0)
                {
                    SetBindingDisplayString(Props.bindingDisplayString);
                    return;
                }

                SetBindingDisplayString(InputActionUtils.GetBindingDisplayString(_pressedControls));

                if (!_pressedControls.All(IsModifier))
                {
                    SetupConflictingInputActionName();
                }
            }

            private static bool IsModifier(InputControl inputControl) => inputControl.usages.Any(y => y == "Modifier");
        }

        [RishValueType]
        public struct RebindOverlayProps
        {
            public Guid inputActionId;
            public int bindingIndex;
            public RishString inputActionName;
            public RishString bindingDisplayString;

            [IgnoreComparison]
            public Action<bool> onClose;
        }

        [RishValueType]
        public struct RebindOverlayState
        {
            public RishString defaultBindingDisplayString;
            public RishString bindingDisplayString;
            public int maxModifiers;
            public RishString conflictingInputActionName;
        }
    }
}