using System;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class EmpireCurrency : RishElement<DustProps, DustState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.global.Db.EmpireState.OnUpdate += EmpireState_OnUpdate;
                SpacetimeService.global.Db.EmpireRankState.OnUpdate += EmpireRankState_OnUpdate;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnInsert += EmpirePlayerDataState_OnInsert;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate += EmpirePlayerDataState_OnUpdate;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnDelete += EmpirePlayerDataState_OnDelete;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.global.Db.EmpireState.OnUpdate -= EmpireState_OnUpdate;
                SpacetimeService.global.Db.EmpireRankState.OnUpdate -= EmpireRankState_OnUpdate;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnInsert -= EmpirePlayerDataState_OnInsert;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate -= EmpirePlayerDataState_OnUpdate;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnDelete -= EmpirePlayerDataState_OnDelete;
            }

            void IPropsListener.PropsDidChange()
            {
                InitState();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() =>


                DropContainer.Create(
                content: Div.Create(
                className: "mt-6",
                children: new Children
                {
                    ComplexContainer.Create(
                        className: "p-4",
                        content: VStack.Create(
                            className: "align-items-center",
                            gap: 3,
                            children: new Children
                            {
                                H1.Create(
                                    className: "mt-3",
                                    text: State.totalDust.ToString("N0")),
                                H5.Create(text: $"{{0}}'s {{1}}|~{I18N.DontLocalize(State.empireName)}|~{ItemDesc.EmpireCurrencyName}"),
                                Image.Create(
                                    className: new ClassName
                                    {
                                        "themed",
                                        "tint-wine--2"
                                    },
                                    spriteAddress: "UI/claim-supplies-divider"),
                                P.Create(text: $"Drag and drop <b>{{0}}</b> here to donate to the empire.|~{ItemDesc.EmpireCurrencyName}", enableRichText: true),
                                State.canWithdraw ? SmallButton.Create(label: $"Withdraw {{0}}|~{ItemDesc.EmpireCurrencyName}", action: StartWithdraw) : Element.Null,
                            }),
                        borderDetails: RTLDetails.Complex()),
                    Image.Create(
                        className: new ClassName
                        {
                            "empire-shard-lg",
                            "position-absolute",
                            "top-0",
                            "left-50",
                            "translate-middle"
                        },
                        spriteAddress: ItemDesc.EmpireCurrencySpriteAddress)
                }),
                canDrop: CanDrop,
                onDrop: OnDrop);

            private void StartWithdraw()
            {
                using (ManagedContext.New())
                {
                    Props.overlayChangedAction?.Invoke(new ModalOverlay
                    {
                        border = RTLDetails.Simple(),
                        content = WithdrawEmpireCurrencyOverlay.Create(
                            empireEntityId: Props.empireEntityId,
                            overlayChangedAction: Props.overlayChangedAction)
                    });
                }
            }

            private void Cancel() => Props.overlayChangedAction?.Invoke(Element.Null);

            private void InitState()
            {
                var empireState = SpacetimeService.global.Db.EmpireState.EntityId.Find(Props.empireEntityId);
                if (empireState == null)
                {
                    return;
                }

                SetEmpireName(empireState.CensoredName);
                SetTotalDust(empireState.EmpireCurrencyTreasury);
                UpdateCanWithdraw();
            }

            private void EmpireState_OnUpdate(Global.EventContext dbEvent, Global.EmpireState oldValue, Global.EmpireState newValue)
            {
                if (newValue.EntityId == Props.empireEntityId)
                {
                    SetEmpireName(newValue.CensoredName);
                    SetTotalDust(newValue.EmpireCurrencyTreasury);
                }
            }

            private void EmpirePlayerDataState_OnInsert(Global.EventContext context, Global.EmpirePlayerDataState row)
            {
                if (row.EntityId != Player.LocalEntityId)
                {
                    return;
                }
                UpdateCanWithdraw();
            }

            private void EmpirePlayerDataState_OnDelete(Global.EventContext context, Global.EmpirePlayerDataState row)
            {
                if (row.EntityId != Player.LocalEntityId)
                {
                    return;
                }
                UpdateCanWithdraw();
            }

            private void EmpirePlayerDataState_OnUpdate(Global.EventContext context, Global.EmpirePlayerDataState oldRow, Global.EmpirePlayerDataState newRow)
            {
                if (newRow.EntityId != Player.LocalEntityId)
                {
                    return;
                }
                UpdateCanWithdraw();
            }

            private void EmpireRankState_OnUpdate(Global.EventContext context, Global.EmpireRankState oldRow, Global.EmpireRankState newRow)
            {
                if (Global.EmpirePlayerDataState.TryGet(Player.LocalEntityId, out var empirePlayerDataState))
                {
                    if (empirePlayerDataState.EmpireEntityId == newRow.EmpireEntityId)
                    {
                        UpdateCanWithdraw();
                    }
                }
            }

            void UpdateCanWithdraw()
            {
                if (Global.EmpirePlayerDataState.TryGet(Player.LocalEntityId, out var empirePlayerDataState))
                {
                    var canWithdraw = empirePlayerDataState.HasPermission(Global.EmpirePermission.WithdrawEmpireCurrency);
                    SetCanWithdraw(canWithdraw);
                }
                else
                {
                    SetCanWithdraw(false);
                }
            }

            private bool CanDrop(UIPocketKey key)
            {
                var inventory = InventoryState.Get(key.inventoryEntityId);
                var pocket = inventory.Pockets[key.index];
                if (pocket.Contents != null)
                {
                    if (pocket.Contents.ItemType == ItemType.Item && pocket.Contents.ItemId == ItemDesc.EmpireCurrencyId)
                    {
                        return true;
                    }
                }
                return false;
            }

            private void OnDrop(UIPocketKey key)
            {
                var inventory = InventoryState.Get(key.inventoryEntityId);
                var pocket = inventory.Pockets[key.index];
                if (pocket.Contents != null)
                {
                    if (pocket.Contents.ItemType == ItemType.Item && pocket.Contents.ItemId == ItemDesc.EmpireCurrencyId)
                    {
                        using (ManagedContext.New())
                        {
                            UIState.ShowTakeover(new SimpleTakeover
                            {
                                title = $"Donate {{0}}|~{ItemDesc.EmpireCurrencyName}",
                                message = $"Are you sure you want to donate {{0}} {{1}} to {{2}}?|~{pocket.Contents.Quantity}|~{ItemDesc.EmpireCurrencyName}|~{State.empireName}",
                                submitText = "Yes",
                                submitAction = () => RequestManager.Shared.EmpireDonateItem(key.inventoryEntityId, key.index),
                                showCancel = true
                            });
                        }
                    }
                }
            }
        }

        [RishValueType]
        public struct DustProps
        {
            public ulong empireEntityId;
            public byte? localPlayerRank;

            [IgnoreComparison]
            public Action<ModalOverlay> overlayChangedAction;
        }

        [RishValueType]
        public struct DustState
        {
            public RishString empireName;
            public uint totalDust;
            public bool canWithdraw;
        }
    }
}
