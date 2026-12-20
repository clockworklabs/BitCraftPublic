using System;
using BitCraft.Global;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class RenameEmpireOverlay : RishElement<RenameEmpireOverlayProps, RenameEmpireOverlayState>
        {
            protected override Element Render() => VStack.Create(
                className: new ClassName
                {
                    "empire-modal-overlays",
                    "text-center",
                    "themed",
                    "text-azure"
                },
                gap: 3,
                children: new Children
                {
                    H4.Create(text: "Rename Empire"),
                    P.Create(text: "Do you want to rename your empire?"),
                    P.Create(
                        className: "text-red",
                        text: $"{{0}} {{1}} are required to rename the empire. Those will not be refunded.|~{Spacetime.ParametersDesc.Values.EmpireRenameCurrencyCost}|~{Spacetime.ItemDesc.EmpireCurrencyName}"),
                    P.Create(text: "Enter the new empire name:"),
                    TextInput.Create(
                        value: State.newName,
                        displayValue: "Empire name",
                        displayValueIsPlaceholder: true,
                        onChange: SetNewName),
                    HStack.Create(
                        gap: 2,
                        children: new Children
                        {
                            SmallButton.Create(
                                className: "flex-basis-50",
                                type: SmallButton.Type.Secondary,
                                label: "Cancel",
                                action: OnCancelButtonClicked),
                            SmallButton.Create(
                                className: "flex-basis-50",
                                label: "Rename",
                                disabled: State.newName.IsEmpty,
                                action: OnRenameButtonClicked)
                        })
                });

            private void OnRenameButtonClicked()
            {
                using (ManagedContext.New())
                {
                    UIState.ShowTakeover(new SimpleTakeover
                    {
                        title = "Are you sure you want to rename your empire?",
                        message = $"1000 {{0}} will be consumed to rename your empire to: {{1}}.|~{BitCraft.Spacetime.ItemDesc.EmpireCurrencyName}|~{State.newName}",
                        submitText = "Rename",
                        critical = true,
                        className = new ClassName
                        {
                            "text-red",
                            "text-center"
                        },
                        irreversible = true,
                        showCancel = true,
                        submitAction = () =>
                        {
                            SpacetimeService.global.Reducers.EmpireRename(State.newName);
                            Props.overlayChangedAction?.Invoke(Element.Null);
                        }
                    });
                }
            }

            private void OnCancelButtonClicked() => Props.overlayChangedAction?.Invoke(Element.Null);

            private void SetNewName(string v) => SetNewName((RishString)v);
        }

        [RishValueType]
        public struct RenameEmpireOverlayProps
        {
            [IgnoreComparison]
            public Action<ModalOverlay> overlayChangedAction;
        }

        [RishValueType]
        public struct RenameEmpireOverlayState
        {
            public RishString newName;
        }
    }
}