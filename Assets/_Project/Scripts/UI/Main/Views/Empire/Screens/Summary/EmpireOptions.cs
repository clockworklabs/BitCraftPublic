using System;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class EmpireOptions : RishElement<EmpireOptionsProps>
        {
            protected override Element Render() => EmpireStack.Create(
                title: "Empire options",
                icon: BasicIcons.Stack,
                hideSearchFilter: true,
                content: HStack.Create(
                    className: new ClassName
                    {
                        "empire-options",
                        "flex-grow-1"
                    },
                    gap: 3,
                    children: new Children
                    {
                        LargeTile.Create(
                            children: new Children
                            {
                                Icon.Create(
                                    size: 6,
                                    symbol: SimplifiedIcons.EmblemEditor),
                                H6.Create(text: "Edit Emblem"),
                                P.Create(text: "Change the way your empire's emblem looks")
                            },
                            action: OnEditEmblemButtonClicked
                        ),
                        LargeTile.Create(
                            children: new Children
                            {
                                Icon.Create(
                                    size: 6,
                                    symbol: SimplifiedIcons.SubmitEmpire),
                                H6.Create(text: "Submit Empire"),
                                P.Create(text: "Merge your empire with another, forgoing all leadership.")
                            },
                            action: OnSubmitEmpireButtonClicked
                        ),
                        LargeTile.Create(
                            children: new Children
                            {
                                Icon.Create(
                                    size: 6,
                                    symbol: SimplifiedIcons.Delete),
                                H6.Create(text: "Delete Empire"),
                                P.Create(text: "Dissolve empire, releasing all citizens and towns.")
                            },
                            action: OnDeleteEmpireButtonClicked)
                    }),
                backAction: OnBackButtonClicked,
                overlayChangedAction: Props.overlayChangedAction,
                showRenameButton: true);

            private void OnBackButtonClicked() => Props.backAction?.Invoke();

            private void OnEditEmblemButtonClicked() => UIState.Open(ModalType.EmblemEditor, new EmblemEditorModalProps { empireEntityId = Props.empireEntityId });

            private void OnSubmitEmpireButtonClicked()
            {
                using (ManagedContext.New())
                {
                    Props.overlayChangedAction?.Invoke(new ModalOverlay
                    {
                        border = RTLDetails.Balanced(),
                        content = SubmitEmpireOverlay.Create(
                            empireEntityId: Props.empireEntityId,
                            overlayChangedAction: Props.overlayChangedAction)
                    });
                }
            }

            private void OnDeleteEmpireButtonClicked()
            {
                using (ManagedContext.New())
                {
                    Props.overlayChangedAction?.Invoke(new ModalOverlay
                    {
                        border = RTLDetails.Balanced(),
                        content = DeleteEmpireOverlay.Create(
                            empireEntityId: Props.empireEntityId,
                            overlayChangedAction: Props.overlayChangedAction)
                    });
                }
            }
        }

        [RishValueType]
        public struct EmpireOptionsProps
        {
            public ulong empireEntityId;

            [IgnoreComparison]
            public Action backAction;

            [IgnoreComparison]
            public Action<ModalOverlay> overlayChangedAction;
        }
    }
}