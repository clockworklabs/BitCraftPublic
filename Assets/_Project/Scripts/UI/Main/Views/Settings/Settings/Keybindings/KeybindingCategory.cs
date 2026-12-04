using System;
using System.Collections.Generic;
using System.Linq;
using RishUI;
using RishUI.MemoryManagement;
using UnityEngine.InputSystem;

namespace BitCraft.UI.Randy
{
    public partial class SettingsContent
    {
        private partial class KeybindingCategory : RishElement<KeybindingCategoryProps, KeybindingCategoryState>, IPropsListener<KeybindingCategoryProps>
        {
            private static Dictionary<string, bool> Expanded { get; } = new();
            public static void ClearExpanded() => Expanded.Clear();

            void IPropsListener<KeybindingCategoryProps>.PropsDidChange(KeybindingCategoryProps? prev)
            {
                bool mustSetExpanded, mustSetupKeybindings;
                if (prev.HasValue)
                {
                    var prevValue = prev.Value;

                    mustSetExpanded = !RishUtils.Compare(prevValue.name, Props.name);
                    mustSetupKeybindings = !RishUtils.Compare(prevValue.inputActionIds, Props.inputActionIds);
                }
                else
                {
                    mustSetExpanded = true;
                    mustSetupKeybindings = true;
                }

                if (mustSetExpanded)
                {
                    SetExpanded(Expanded.GetValueOrDefault(Props.name, false));
                }
                if (mustSetupKeybindings)
                {
                    SetupKeybindings();
                }
            }
            void IPropsListener<KeybindingCategoryProps>.PropsWillChange() { }

            protected override Element Render() => LargeExpandableView.Create(
                name: Props.name,
                content: VStack.Create(gap: 2, children: State.keybindings),
                expanded: State.expanded,
                onExpanded: SetExpanded);

            private void SetupKeybindings()
            {
                using (ManagedContext.New())
                {
                    var keybindings = new Children();

                    ulong key = 1;
                    foreach (var inputActionId in Props.inputActionIds)
                    {
                        var inputAction = HotkeysActions.Controls.FindAction(inputActionId.ToString());
                        if (inputAction == null)
                        {
                            continue;
                        }

                        var bindingCount = inputAction.bindings.Count(x => !x.isPartOfComposite);
                        if (bindingCount == 0)
                        {
                            continue;
                        }

                        var compositeCount = (inputAction.bindings.Count - bindingCount) / bindingCount;
                        if (compositeCount <= 3)
                        {
                            keybindings.Add(Keybinding.Create(
                                key: key++,
                                id: inputActionId,
                                primaryBindingIndex: 0,
                                secondaryBindingIndex: bindingCount > 1 ? 1 + compositeCount : -1,
                                onOverlay: OnOverlay));
                            continue;
                        }

                        //Create a row for each composite
                        for (var i = 0; i < compositeCount; i++)
                        {
                            keybindings.Add(Keybinding.Create(
                                key: key++,
                                id: inputActionId,
                                primaryBindingIndex: 1 + i,
                                secondaryBindingIndex: bindingCount > 1 ? 2 + compositeCount + i : -1,
                                onOverlay: OnOverlay));
                        }
                    }

                    SetKeybindings(keybindings);
                }
            }

            private void OnOverlay(ModalOverlay modalOverlay) => Props.onOverlay?.Invoke(modalOverlay);

            private void SetExpanded(bool value)
            {
                Expanded[Props.name] = value;

                RishSetExpanded(value);
            }
        }

        [RishValueType]
        public struct KeybindingCategoryProps
        {
            public RishString name;
            public RishList<Guid> inputActionIds;

            [IgnoreComparison]
            public Action<ModalOverlay> onOverlay;
        }

        [RishValueType]
        public struct KeybindingCategoryState
        {
            public bool expanded;
            public Children keybindings;
        }
    }
}