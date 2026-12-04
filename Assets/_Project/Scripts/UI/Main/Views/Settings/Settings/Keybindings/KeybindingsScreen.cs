using System;
using System.Collections.Generic;
using System.Linq;
using RishUI;
using RishUI.MemoryManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BitCraft.UI.Randy
{
    public partial class SettingsContent
    {
        public partial class KeybindingsScreen : RishElement<KeybindingsScreenProps, KeybindingsScreenState>, IMountingListener
        {
            public static ControlSchemeOverlay.ControlScheme MostRecentlySetScheme;
            private static readonly InputAction[] InputActions;

            private static readonly Dictionary<string, InputAction[]> InputActionsByCategory = new()
            {
                {
                    "General",
                    new[]
                    {
                        HotkeysActions.Hotkeys.EnableBackgroundMode
                    }
                },
                {
                    "Movement & Interaction",
                    new[]
                    {
                        HotkeysActions.BasicControls.MoveToCursor,
                        HotkeysActions.BasicControls.Interact,
                        HotkeysActions.BasicControls.TargetMoveInteract,
                        HotkeysActions.BasicControls.TargetContextMenu,
                        HotkeysActions.BasicControls.MoveOnMap,
                        HotkeysActions.BasicControls.Target,
                        HotkeysActions.BasicControls.CancelMove,
                        HotkeysActions.Hotkeys.TargetCycling,
                        HotkeysActions.BasicControls.Move,
                        HotkeysActions.BasicControls.ToggleRPWalk,
                        // Disabling AutoRun for now
                        // HotkeysActions.BasicControls.Autorun,
                    }
                },
                {
                    "Camera",
                    new[]
                    {
                        HotkeysActions.BasicControls.CameraRotate,
                        HotkeysActions.BasicControls.CameraPan,
                        HotkeysActions.BasicControls.ResetCamera,
                        HotkeysActions.Hotkeys.HideNearbyTrees,
                    }
                },
                {
                    "Quick Actions",
                    new[]
                    {
                        HotkeysActions.BasicControls.QuickClimb,
                        HotkeysActions.BasicControls.RegionTeleport,
                        HotkeysActions.Hotkeys.QuickEatFirstFood,
                        HotkeysActions.Hotkeys.QuickDeployStore,
                        HotkeysActions.Hotkeys.QuickBoard,
                    }
                },
                {
                    "Action Bar",
                    new[]
                    {
                        HotkeysActions.Hotkeys.ToggleActionBar,
                        HotkeysActions.Hotkeys.ActionBar1,
                        HotkeysActions.Hotkeys.ActionBar2,
                        HotkeysActions.Hotkeys.ActionBar3,
                        HotkeysActions.Hotkeys.ActionBar4,
                        HotkeysActions.Hotkeys.ActionBar5,
                        HotkeysActions.Hotkeys.ActionBar6,
                        HotkeysActions.Hotkeys.ActionBar7,
                        HotkeysActions.Hotkeys.ActionBar8,
                        HotkeysActions.Hotkeys.ActionBar9,
                        HotkeysActions.Hotkeys.ActionBar0,
                        HotkeysActions.Hotkeys.ActionBarMinus,
                        HotkeysActions.Hotkeys.ActionBarEqual,
                        HotkeysActions.Hotkeys.ActionBarUp,
                        HotkeysActions.Hotkeys.ActionBarDown,
                        HotkeysActions.Hotkeys.ActionBarDrawer1,
                        HotkeysActions.Hotkeys.ActionBarDrawer2,
                        HotkeysActions.Hotkeys.ActionBarDrawer3,
                        HotkeysActions.Hotkeys.ActionBarDrawer4,
                    }
                },
                {
                    "Tooltips",
                    new[]
                    {
                        HotkeysActions.Hotkeys.ShowWorldspaceTooltipsToggle,
                        HotkeysActions.Hotkeys.ShowWorldspaceTooltipsHold,
                    }
                },
                {
                    "Window Shortcuts",
                    new[]
                    {
                        HotkeysActions.Hotkeys.Achievements,
                        HotkeysActions.Hotkeys.Build,
                        HotkeysActions.Hotkeys.Character,
                        HotkeysActions.Hotkeys.Claim,
                        HotkeysActions.Hotkeys.Compendium,
                        HotkeysActions.Hotkeys.Chat,
                        HotkeysActions.Hotkeys.ChatExpanded,
                        HotkeysActions.Hotkeys.Empire,
                        HotkeysActions.Hotkeys.HexiteExchange,
                        HotkeysActions.Hotkeys.Inventory,
                        HotkeysActions.Hotkeys.Map,
                        HotkeysActions.Hotkeys.MarketSearch,
                        HotkeysActions.Hotkeys.Vault,
                        HotkeysActions.Hotkeys.TravelerTasks,
                        HotkeysActions.Hotkeys.Social,
                        HotkeysActions.Hotkeys.Abilities,
                        HotkeysActions.Hotkeys.QuestLog,
                    }
                },
            };

            public static readonly InputAction[] InWorldMoveActions = new[]
            {
                HotkeysActions.BasicControls.MoveToCursor,
                HotkeysActions.BasicControls.Interact,
                HotkeysActions.BasicControls.TargetMoveInteract,
                HotkeysActions.BasicControls.TargetContextMenu, // TODO: We should remove this from here to allow copy coordinates hyperlinks from the map. But it's currently somewhat broken. We should revisit.
                HotkeysActions.BasicControls.Target,
            };

            static KeybindingsScreen()
            {
                InputActions = InputActionsByCategory.Values.SelectMany(x => x).ToArray();
            }

            void IMountingListener.ElementDidMount()
            {
                HotkeysActions.Hotkeys.Disable();
                HotkeysActions.BasicControls.Disable();
                HotkeysActions.Hotkeys.ToggleSettings.Enable();

                SetupCategories();
            }

            void IMountingListener.ElementWillUnmount()
            {
                HotkeysActions.Hotkeys.Enable();
                HotkeysActions.BasicControls.Enable();

                KeybindingCategory.ClearExpanded();
            }

            protected override Element Render() => VStack.Create(
                className: "flex-grow-1",
                gap: 4,
                children: new Children
                {
                    VScrollView.Create(
                        className: "flex-grow-1",
                        gap: 1,
                        children: new Children { State.categories }),
                    HStack.Create(
                        className: "justify-content-between",
                        children: new Children
                        {
                            SmallButton.Create(
                                type: SmallButton.Type.Secondary,
                                label: "Reset To Defaults",
                                action: OnResetToDefaultsButtonClicked),
                            SmallButton.Create(
                                type: SmallButton.Type.Secondary,
                                label: "Set Control Scheme",
                                action: OnApplyControlSchemeButtonClicked),
                        })
                });

            private void SetupCategories()
            {
                using (ManagedContext.New())
                {
                    var categories = new Children();

                    foreach (var (name, inputActions) in InputActionsByCategory)
                    {
                        categories.Add(KeybindingCategory.Create(
                            key: (ulong)categories.Count,
                            name: name,
                            inputActionIds: inputActions.Select(x => x.id).ToArray(),
                            onOverlay: OnOverlay));
                    }

                    SetCategories(categories);
                }
            }

            private void ResetToDefaults(ControlSchemeOverlay.ControlScheme controlScheme)
            {
                foreach (var inputAction in InputActions)
                {
                    inputAction.RemoveAllBindingOverrides();
                    UserPrefs.SaveInputActionOverrides(inputAction);
                }

                ConfirmControlScheme(controlScheme);
            }

            private void ConfirmControlScheme(ControlSchemeOverlay.ControlScheme controlScheme)
            {
                SetControlScheme(controlScheme);
                HideOverlay();
            }

            // --- Helper functions ---
            private static int GetLastPartOfComposite(InputAction action, int compositeIndex)
            {
                int lastPartIndex = compositeIndex + 1;
                while (lastPartIndex + 1 < action.bindings.Count &&
                       action.bindings[lastPartIndex + 1].isPartOfComposite)
                {
                    lastPartIndex++;
                }
                return lastPartIndex;
            }

            private static void RebindLastCompositePart(InputAction action, string newPath)
            {
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    if (action.bindings[i].isComposite)
                    {
                        int lastPartIndex = GetLastPartOfComposite(action, i);
                        action.ChangeBinding(lastPartIndex).WithPath(newPath);
                        break;
                    }
                }
            }

            public static void SetControlScheme(ControlSchemeOverlay.ControlScheme controlScheme)
            {
                // 1: Disable all actions
                HotkeysActions.BasicControls.Disable();
                MostRecentlySetScheme = controlScheme;

                var panAction = HotkeysActions.BasicControls.CameraPan;

                // 2: Remove overrides (keep CameraPan composite intact)
                HotkeysActions.BasicControls.MoveToCursor.RemoveAllBindingOverrides();
                HotkeysActions.BasicControls.Interact.RemoveAllBindingOverrides();
                HotkeysActions.BasicControls.TargetMoveInteract.RemoveAllBindingOverrides();
                HotkeysActions.BasicControls.TargetContextMenu.RemoveAllBindingOverrides();
                HotkeysActions.BasicControls.CameraRotate.RemoveAllBindingOverrides();
                HotkeysActions.BasicControls.Move.RemoveAllBindingOverrides();
                HotkeysActions.BasicControls.MoveToCursor.RemoveAllBindingOverrides();
                HotkeysActions.BasicControls.Target.RemoveAllBindingOverrides();
                HotkeysActions.BasicControls.CameraPan.RemoveAllBindingOverrides();

                // 3: Apply scheme-specific bindings
                switch (controlScheme)
                {
                    case ControlSchemeOverlay.ControlScheme.LeftClickToMove:
                        UserPrefs.CameraPanSmoothing.TargetValue = true;

                        panAction.Disable();
                        RebindLastCompositePart(panAction, "<Mouse>/middleButton");
                        panAction.Enable();
                        break;

                    case ControlSchemeOverlay.ControlScheme.LeftClickToInteract:
                        HotkeysActions.BasicControls.MoveToCursor.ApplyBindingOverride(1, string.Empty);
                        HotkeysActions.BasicControls.MoveToCursor.ApplyBindingOverride(2, "<Keyboard>/shift");
                        HotkeysActions.BasicControls.MoveToCursor.ApplyBindingOverride(3, "<Mouse>/leftButton");

                        HotkeysActions.BasicControls.TargetMoveInteract.ApplyBindingOverride(1, string.Empty);
                        HotkeysActions.BasicControls.TargetMoveInteract.ApplyBindingOverride(2, string.Empty);
                        HotkeysActions.BasicControls.TargetMoveInteract.ApplyBindingOverride(3, "<Mouse>/leftButton");

                        HotkeysActions.BasicControls.TargetContextMenu.ApplyBindingOverride(1, string.Empty);
                        HotkeysActions.BasicControls.TargetContextMenu.ApplyBindingOverride(2, string.Empty);
                        HotkeysActions.BasicControls.TargetContextMenu.ApplyBindingOverride(3, "<Mouse>/rightButton");

                        panAction.Disable();
                        RebindLastCompositePart(panAction, "<Mouse>/middleButton");
                        panAction.Enable();

                        UserPrefs.CameraPanSmoothing.TargetValue = true;
                        break;

                    case ControlSchemeOverlay.ControlScheme.WASD:
                        // CameraRotate
                        HotkeysActions.BasicControls.CameraRotate.ApplyBindingOverride(6, string.Empty);
                        HotkeysActions.BasicControls.CameraRotate.ApplyBindingOverride(7, string.Empty);
                        HotkeysActions.BasicControls.CameraRotate.ApplyBindingOverride(8, string.Empty);
                        HotkeysActions.BasicControls.CameraRotate.ApplyBindingOverride(9, string.Empty);

                        // Move
                        HotkeysActions.BasicControls.Move.ApplyBindingOverride(1, "<Keyboard>/w");
                        HotkeysActions.BasicControls.Move.ApplyBindingOverride(2, "<Keyboard>/a");
                        HotkeysActions.BasicControls.Move.ApplyBindingOverride(3, "<Keyboard>/s");
                        HotkeysActions.BasicControls.Move.ApplyBindingOverride(4, "<Keyboard>/d");

                        HotkeysActions.BasicControls.MoveToCursor.ApplyBindingOverride(3, string.Empty);
                        HotkeysActions.BasicControls.Target.ApplyBindingOverride(3, "<Mouse>/leftButton");
                        HotkeysActions.BasicControls.TargetMoveInteract.ApplyBindingOverride(3, string.Empty);

                        HotkeysActions.BasicControls.Interact.ApplyBindingOverride(3, "<Mouse>/rightButton");

                        // Save this for game relaunch
                        HotkeysActions.BasicControls.CameraPan.ApplyBindingOverride(3, "<Mouse>/rightButton");

                        panAction.Disable();
                        RebindLastCompositePart(panAction, "<Mouse>/rightButton");
                        panAction.Enable();

                        UserPrefs.CameraPanSmoothing.TargetValue = false;
                        break;
                }

                // 4: Save overrides
                UserPrefs.SaveInputActionOverrides(HotkeysActions.BasicControls.MoveToCursor);
                UserPrefs.SaveInputActionOverrides(HotkeysActions.BasicControls.TargetMoveInteract);
                UserPrefs.SaveInputActionOverrides(HotkeysActions.BasicControls.TargetContextMenu);
                UserPrefs.SaveInputActionOverrides(HotkeysActions.BasicControls.CameraRotate);
                UserPrefs.SaveInputActionOverrides(HotkeysActions.BasicControls.Move);
                UserPrefs.SaveInputActionOverrides(HotkeysActions.BasicControls.Target);
                UserPrefs.SaveInputActionOverrides(HotkeysActions.BasicControls.Interact);
                UserPrefs.SaveInputActionOverrides(HotkeysActions.BasicControls.TargetMoveInteract);
                UserPrefs.SaveInputActionOverrides(HotkeysActions.BasicControls.CameraPan);
                UserPrefs.SaveInputActionOverrides(panAction);
                UserPrefs.CameraPanSmoothing.Apply();
                UserPrefs.CameraPanSmoothing.Save();

                // 5: Update runtime state and reset input
                MoveRecognizer.UpdateKeybindState(CameraController.Instance.ShowingMap);
                InputSystem.ResetDevice(Mouse.current);

                // 6: Re-enable actions
                HotkeysActions.BasicControls.Enable();
            }

            private void OnResetToDefaultsButtonClicked()
            {
                using (ManagedContext.New())
                {
                    OnOverlay(new ModalOverlay
                    {
                        content = ControlSchemeOverlay.Create(
                            title: "Reset to Defaults",
                            text: "Are you sure you want to reset your keybindings to defaults? This cannot be undone.",
                            confirmAction: ResetToDefaults,
                            cancelAction: HideOverlay),
                        border = RTLDetails.Balanced()
                    });
                }
            }

            private void OnApplyControlSchemeButtonClicked()
            {
                using (ManagedContext.New())
                {
                    OnOverlay(new ModalOverlay
                    {
                        content = ControlSchemeOverlay.Create(
                            title: "Set Control Scheme",
                            text: "Are you sure you want to set a control scheme? This will affect Move, Interact and Move + Interact keybindings. This cannot be undone.",
                            confirmAction: ConfirmControlScheme,
                            cancelAction: HideOverlay),
                        border = RTLDetails.Balanced()
                    });
                }
            }

            private void OnOverlay(ModalOverlay modalOverlay) => Props.onOverlay?.Invoke(modalOverlay);

            private void HideOverlay() => OnOverlay(Element.Null);

            public static string GetConflictingInputActionName(InputAction inputAction, int bindingIndex, string bindingDisplayString)
            {
                if (string.IsNullOrEmpty(bindingDisplayString))
                {
                    return string.Empty;
                }

                //Ensure we don't compare to our composite parent
                if (inputAction.bindings[bindingIndex].isPartOfComposite)
                {
                    bindingIndex = inputAction.bindings.ToList().FindLastIndex(bindingIndex, b => b.isComposite);
                }

                foreach (var other in InputActions)
                {
                    for (var i = 0; i < other.bindings.Count; i++)
                    {
                        var binding = other.bindings[i];

                        if (!binding.isPartOfComposite &&
                            (other != inputAction || i != bindingIndex) &&
                            InputActionUtils.GetBindingDisplayString(other, i) == bindingDisplayString &&
                            !AllowConflictingKeybinds(inputAction, other))
                        {
                            return other.name;
                        }
                    }
                }

                return string.Empty;
            }

            public static bool AllowConflictingKeybinds(InputAction action1, InputAction action2)
            {
                if ((action1 == HotkeysActions.BasicControls.MoveOnMap && InWorldMoveActions.Contains(action2)) ||
                    (action2 == HotkeysActions.BasicControls.MoveOnMap && InWorldMoveActions.Contains(action1)))
                {
                    //Allow conflicts between map move and in-world move
                    return true;
                }

                return false;
            }
        }

        [RishValueType]
        public struct KeybindingsScreenProps
        {
            [IgnoreComparison]
            public Action<ModalOverlay> onOverlay;
        }

        [RishValueType]
        public struct KeybindingsScreenState
        {
            public Children categories;
        }
    }
}