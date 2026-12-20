using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class DeleteEmpireOverlay : RishElement<DeleteEmpireOverlayProps, DeleteEmpireOverlayState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                InitState();
            }

            void IPropsListener.PropsWillChange()
            {
            }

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
                    H4.Create(text: "Delete Empire"),
                    P.Create(
                        className: "text-red",
                        text: "Deleting your empire will be permanent and cannot be undone."),
                    HStack.Create(
                        gap: 2,
                        children: new Children
                        {
                            SmallButton.Create(
                                className: "flex-basis-50",
                                label: "Delete",
                                disabled: State.capitalBuildingEntityId == 0,
                                action: OnDeleteButtonClicked),
                            SmallButton.Create(
                                className: "flex-basis-50",
                                type: SmallButton.Type.Secondary,
                                label: "Cancel",
                                action: OnCancelButtonClicked)
                        })
                });

            private void InitState()
            {
                if (!Global.EmpireState.TryGet(Props.empireEntityId, out var empireState))
                {
                    return;
                }

                SetCapitalBuildingEntityId(empireState.CapitalBuildingEntityId);
                SetEmpireName(empireState.CensoredName);
            }

            private void OnDeleteButtonClicked()
            {
                using (ManagedContext.New())
                {
                    UIState.ShowTakeover(new SimpleTakeover
                    {
                        title = "Are you sure you want to delete your empire?",
                        message =
                            $"Donated {{0}} will be lost and {{1}} spent creating and developing the empire will not be refunded. Additionally, any Hexite Foundry will be destroyed along with its contents.|~{ItemDesc.EmpireCurrencyName}|~{ItemDesc.EmpireCurrencyName}",
                        submitText = "Delete",
                        critical = true,
                        className = new ClassName { "text-red", "text-center" },
                        irreversible = true,
                        showCancel = true,
                        submitAction = () =>
                        {
                            RequestManager.Shared.EmpireDismantle(State.capitalBuildingEntityId);
                            Props.overlayChangedAction?.Invoke(Element.Null);
                        },
                    });
                }
            }

            private void OnCancelButtonClicked() => Props.overlayChangedAction?.Invoke(Element.Null);
        }

        [RishValueType]
        public struct DeleteEmpireOverlayProps
        {
            public ulong empireEntityId;

            [IgnoreComparison]
            public Action<ModalOverlay> overlayChangedAction;
        }

        [RishValueType]
        public struct DeleteEmpireOverlayState
        {
            public ulong capitalBuildingEntityId;
            public RishString empireName;
        }
    }
}