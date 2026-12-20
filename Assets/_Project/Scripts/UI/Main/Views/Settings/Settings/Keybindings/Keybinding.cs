using System;
using System.Globalization;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class SettingsContent
    {
        private partial class Keybinding : RishElement<KeybindingProps, KeybindingState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                SetupName();
                SetupBindings();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => HStack.Create(
                className: "align-items-center",
                gap: 3,
                children: new Children
                {
                    P.Create(text: State.name),
                    FlexibleRTL.Create(className: "flex-grow-1"),
                    HStack.Create(className: "justify-content-end", gap: 1, children: State.bindings),
                    // SmallButton.Create(type: SmallButton.Type.Secondary, action: Restore, icon: BasicIcons.Reset) // TODO
                });

            private void Restore() => UnityEngine.Debug.Log("TODO");

            private void SetupName()
            {
                var inputAction = HotkeysActions.Controls.FindAction(Props.id.ToString());

                var primaryBinding = inputAction.bindings[Props.primaryBindingIndex];
                if (primaryBinding.isPartOfComposite)
                {
                    SetName($"{{0}} {{1}}|~{inputAction.name}|~{CultureInfo.InvariantCulture.TextInfo.ToTitleCase(primaryBinding.name)}");
                    return;
                }

                SetName(inputAction.name);
            }

            private void SetupBindings()
            {
                using (ManagedContext.New())
                {
                    SetBindings(new Children
                    {
                        KeybindingButton.Create(
                            key: 1,
                            inputActionId: Props.id,
                            bindingIndex: Props.primaryBindingIndex,
                            inputActionName: State.name,
                            onOverlay: OnOverlay),
                        Props.secondaryBindingIndex != -1
                            ? KeybindingButton.Create(
                                key: 2,
                                inputActionId: Props.id,
                                bindingIndex: Props.secondaryBindingIndex,
                                inputActionName: State.name,
                                onOverlay: OnOverlay)
                            : Element.Null
                    });
                }
            }

            private void OnOverlay(ModalOverlay modalOverlay) => Props.onOverlay?.Invoke(modalOverlay);
        }

        [RishValueType]
        public struct KeybindingProps
        {
            public Guid id;
            public int primaryBindingIndex;
            public int secondaryBindingIndex;

            [IgnoreComparison]
            public Action<ModalOverlay> onOverlay;
        }

        [RishValueType]
        public struct KeybindingState
        {
            public RishString name;
            public Children bindings;
        }
    }
}