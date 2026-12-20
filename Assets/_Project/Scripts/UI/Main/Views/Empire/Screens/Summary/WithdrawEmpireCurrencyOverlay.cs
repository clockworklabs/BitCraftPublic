using System;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class WithdrawEmpireCurrencyOverlay : RishElement<WithdrawEmpireCurrencyOverlayProps, WithdrawEmpireCurrencyOverlayState>, IMountingListener, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                InitState();
            }

            void IPropsListener.PropsWillChange()
            {
            }

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.global.Db.EmpireState.OnUpdate += EmpireState_OnUpdate;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.global.Db.EmpireState.OnUpdate -= EmpireState_OnUpdate;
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
                    H4.Create(text: $"Withdraw {{0}}|~{ItemDesc.EmpireCurrencyName}"),
                    RTL.Create(
                        size: RTL.Size.S400,
                        details: RTLDetails.Simple()),
                    SimpleContainer.Create(
                        className: "p-3",
                        content: HStack.Create(
                            className: new ClassName
                            {
                                "align-items-center",
                                "text-left"
                            },
                            gap: 2,
                            children: new Children
                            {
                                Image.Create(
                                    className: "empire-shard-md",
                                    spriteAddress: ItemDesc.EmpireCurrencySpriteAddress),
                                VStack.Create(
                                    className: "flex-grow-1",
                                    gap: 2,
                                    children: new Children
                                    {
                                        P.Create(text: ItemDesc.EmpireCurrencyName),
                                        H6.Create(text: State.empireCurrencyCount.ToString())
                                    })
                            })),
                    NumericInput.Create(
                        value: State.withdrawCount,
                        range: new Vector2Int(0, State.empireCurrencyCount),
                        step: 1,
                        showSlider: true,
                        showMax: true,
                        onChange: v => SetWithdrawCount(Mathf.Clamp(v, 0, State.empireCurrencyCount))),
                    VStack.Create(
                        gap: 2,
                        children: new Children
                        {
                            SmallButton.Create(
                                label: "Withdraw",
                                disabled: State.withdrawCount <= 0,
                                action: Sappy.OnWithdrawButtonClicked),
                            SmallButton.Create(
                                type: SmallButton.Type.Secondary,
                                label: "Cancel",
                                action: Sappy.OnCancelButtonClicked)
                        })
                });

            private void EmpireState_OnUpdate(Global.EventContext dbEvent, Global.EmpireState oldValue, Global.EmpireState newValue)
            {
                if (newValue.EntityId == Props.empireEntityId)
                {
                    InitState();
                }
            }


            private void InitState()
            {
                if (!Global.EmpireState.TryGet(Props.empireEntityId, out var empireState))
                {
                    return;
                }

                SetEmpireCurrencyCount((int)empireState.EmpireCurrencyTreasury);
            }
            
            [SapTarget]
            private void OnWithdrawButtonClicked()
            {
                SpacetimeService.conn.Reducers.EmpireWithdrawItem(ItemDesc.EmpireCurrencyId, ItemType.Item, (uint)State.withdrawCount);
                Props.overlayChangedAction?.Invoke(Element.Null);
            }

            [SapTarget]
            private void OnCancelButtonClicked() => Props.overlayChangedAction?.Invoke(Element.Null);
        }

        [RishValueType]
        public struct WithdrawEmpireCurrencyOverlayProps
        {
            public ulong empireEntityId;

            [IgnoreComparison]
            public Action<ModalOverlay> overlayChangedAction;
        }

        [RishValueType]
        public struct WithdrawEmpireCurrencyOverlayState
        {
            public int withdrawCount;
            public int empireCurrencyCount;
        }
    }
}