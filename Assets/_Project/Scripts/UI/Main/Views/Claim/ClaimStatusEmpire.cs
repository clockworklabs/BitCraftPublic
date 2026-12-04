using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class ClaimModalView
    {
        public partial class ClaimStatusEmpire : RishElement<ClaimStatusEmpireProps, ClaimStatusEmpireState>, IMountingListener, IPropsListener
        {
            private enum DropdownActions { MoveCapitol, JoinEmpire, LeaveEmpire, TakeEmperorship, CreateEmpire, AlignWithEmpire, WithdrawFromEmpire, Research, ViewEmpire }

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.global.Db.EmpireSettlementState.OnUpdate += EmpireSettlementState_OnUpdate;
                SpacetimeService.global.Db.EmpireState.OnUpdate += EmpireState_OnUpdate;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnInsert += EmpirePlayerDataState_OnInsert;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnDelete += EmpirePlayerDataState_OnDelete;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate += EmpirePlayerDataState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.global.Db.EmpireSettlementState.OnUpdate -= EmpireSettlementState_OnUpdate;
                SpacetimeService.global.Db.EmpireState.OnUpdate -= EmpireState_OnUpdate;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnInsert -= EmpirePlayerDataState_OnInsert;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnDelete -= EmpirePlayerDataState_OnDelete;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate -= EmpirePlayerDataState_OnUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                var claim = ClaimState.Get(Props.entityId);

                SetBuildingEntityId(claim?.OwnerBuildingEntityId ?? 0);
                Setup(Global.EmpireSettlementState.Get(State.buildingEntityId));
                Setup(Global.EmpirePlayerDataState.Get(Player.LocalEntityId));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                var researched = Props.empireResearched;
                var aligned = researched && State.empireEntityId > 0;
                var isCapital = aligned && State.empireCapitalBuildingEntityId == State.buildingEntityId;
                var isDisabled = !Props.canInteract || (!aligned && Props.localPlayerPermissions < ClaimMemberPermissionsCode.Owner);
                var content = InteractableSimpleContainer.Create(
                    className: new ClassName
                    {
                        "claim-status-interactable-element",
                        "p-3",
                        isDisabled ? "pointer-none" : null
                    },
                    content: HStack.Create(
                        className: "align-items-center",
                        gap: 2,
                        children: new Children
                        {
                            VStack.Create(
                                className: new ClassName
                                {
                                    "flex-grow-1",
                                    "align-items-end"
                                },
                                gap: 2,
                                children: new Children
                                {
                                    H6.Create(className: "text-ellipsis", text: aligned ? State.empireName : "Empire", skipI18N: aligned),
                                    P.Create(className: "text-ellipsis", text: researched ? aligned ? isCapital ? "Empire Capital" : "Empire Aligned" : "Unaligned" : "Locked")
                                }),
                            isDisabled ? Element.Null : Icon.Create(size: 3, symbol: BasicIcons.ChevronDown)
                        }));

                if (isDisabled) return content;

                var options = new RishList<DropdownOption>();

                if (aligned)
                {
                    if (Props.localPlayerPermissions >= ClaimMemberPermissionsCode.Owner && !isCapital)
                    {
                        options.Add(new DropdownOption
                        {
                            label = "Withdraw from Empire",
                            index = (int)DropdownActions.WithdrawFromEmpire
                        });
                    }
                    if (State.empireEntityId == State.localPlayerEmpireEntityId)
                    {
                        if (isCapital)
                        {
                            if (Props.localPlayerPermissions >= ClaimMemberPermissionsCode.Owner && !State.isLocalPlayerEmperor)
                            {
                                options.Add(new DropdownOption
                                {
                                    label = "Take Emperorship",
                                    index = (int)DropdownActions.TakeEmperorship
                                });
                            }
                        }
                        else
                        {
                            if (State.isLocalPlayerEmperor)
                            {
                                options.Add(new DropdownOption
                                {
                                    label = "Move Capital",
                                    index = (int)DropdownActions.MoveCapitol
                                });
                            }
                        }

                        if (!State.isLocalPlayerEmperor)
                        {
                            options.Add(new DropdownOption
                            {
                                label = "Leave Empire",
                                index = (int)DropdownActions.LeaveEmpire
                            });
                        }
                    }
                    else
                    {
                        options.Add(new DropdownOption
                        {
                            label = "Join Empire",
                            index = (int)DropdownActions.JoinEmpire
                        });
                    }

                    options.Add(new DropdownOption
                    {
                        label = "View Empire",
                        index = (int)DropdownActions.ViewEmpire
                    });
                }
                else if (researched)
                {
                    if (State.localPlayerEmpireEntityId <= 0)
                    {
                        options.Add(new DropdownOption
                        {
                            label = "Create an Empire",
                            index = (int)DropdownActions.CreateEmpire
                        });
                    }
                    options.Add(new DropdownOption
                    {
                        label = "Align with an Empire",
                        index = (int)DropdownActions.AlignWithEmpire
                    });
                }
                else
                {
                    options.Add(new DropdownOption
                    {
                        label = "Research",
                        index = (int)DropdownActions.Research
                    });
                }

                return AbstractDropdown.Create(
                    normal: content,
                    menuSide: AbstractDropdown.MenuSide.Right,
                    index: -1,
                    options: options,
                    action: Sappy.OnAction.Callback);
            }

            [SapTarget]
            private void OnAction(int index)
            {
                switch ((DropdownActions)index)
                {
                    case DropdownActions.MoveCapitol:
                        MoveCapitol();
                        break;
                    case DropdownActions.JoinEmpire:
                        JoinEmpire();
                        break;
                    case DropdownActions.LeaveEmpire:
                        LeaveEmpire();
                        break;
                    case DropdownActions.TakeEmperorship:
                        TakeEmperorship();
                        break;
                    case DropdownActions.CreateEmpire:
                        StartEmpire();
                        break;
                    case DropdownActions.AlignWithEmpire:
                        AlignEmpire();
                        break;
                    case DropdownActions.WithdrawFromEmpire:
                        WithdrawFromEmpire();
                        break;
                    case DropdownActions.Research:
                        OpenResearch();
                        break;
                    case DropdownActions.ViewEmpire:
                        ViewEmpire();
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(index), index, null);
                }
            }

            private void MoveCapitol()
            {
                using (ManagedContext.New())
                {
                    OnOverlay(MoveCapitalOverlay.Create(
                        claimEntityId: Props.entityId,
                        empireEntityId: State.empireEntityId,
                        empireName: State.empireName,
                        closeAction: Sappy.CloseOverlay));
                }
            }
            private void AlignEmpire()
            {
                using (ManagedContext.New())
                {
                    OnOverlay(AlignEmpireOverlay.Create(buildingEntityId: State.buildingEntityId, closeAction: Sappy.CloseOverlay));
                }
            }
            private void WithdrawFromEmpire()
            {
                using (ManagedContext.New())
                {
                    OnOverlay(WithdrawEmpireOverlay.Create(buildingEntityId: State.buildingEntityId, empireName: State.empireName, closeAction: Sappy.CloseOverlay));
                }
            }
            private void StartEmpire()
            {
                using (ManagedContext.New())
                {
                    OnOverlay(StartEmpireOverlay.Create(buildingEntityId: State.buildingEntityId, closeAction: Sappy.CloseOverlay));
                }
            }
            private void JoinEmpire() => RequestManager.Shared.EmpirePlayerJoin(State.empireEntityId);
            private void LeaveEmpire()
            {
                using (ManagedContext.New())
                {
                    OnOverlay(EmpireModal.LeaveEmpireOverlay.Create(empireEntityId: State.empireEntityId, closeAction: Sappy.CloseOverlay));
                }
            }

            private void TakeEmperorship() => RequestManager.Shared.EmpireTakeEmperorship();
            private void ViewEmpire() => OnEmpireInspection(State.buildingEntityId, State.empireEntityId);

            private void OpenResearch()
            {
                using (ManagedContext.New())
                {
                    FullScreenContext.Show(Research.Create(entityId: Props.entityId, initialInspectedNodeId: ClaimTechDesc.GetEmpireUpgrade()));
                }
            }

            [SapTarget]
            private void CloseOverlay() => OnOverlay(Element.Null);

            private void EmpireSettlementState_OnUpdate(Global.EventContext dbEvent, Global.EmpireSettlementState oldValue, Global.EmpireSettlementState newValue)
            {
                if (newValue.BuildingEntityId != State.buildingEntityId) return;
                Setup(newValue);
            }

            private void EmpireState_OnUpdate(Global.EventContext dbEvent, Global.EmpireState oldValue, Global.EmpireState newValue)
            {
                if (newValue.EntityId != State.empireEntityId) return;
                Setup(newValue);
            }

            private void EmpirePlayerDataState_OnInsert(Global.EventContext context, Global.EmpirePlayerDataState row)
            {
                if (row.EntityId != Player.LocalEntityId) return;
                Setup(row);
            }
            private void EmpirePlayerDataState_OnDelete(Global.EventContext context, Global.EmpirePlayerDataState row)
            {
                if (row.EntityId != Player.LocalEntityId) return;
                Setup((Global.EmpirePlayerDataState)null);
            }
            private void EmpirePlayerDataState_OnUpdate(Global.EventContext context, Global.EmpirePlayerDataState oldRow, Global.EmpirePlayerDataState newRow)
            {
                if (newRow.EntityId != Player.LocalEntityId) return;
                Setup(newRow);
            }

            private void Setup(Global.EmpireSettlementState state)
            {
                var empireEntityId = state?.EmpireEntityId ?? 0;
                SetEmpireEntityId(empireEntityId);
                Setup(Global.EmpireState.Get(empireEntityId));
            }

            private void Setup(Global.EmpireState state)
            {
                SetEmpireName(state?.CensoredName);
                SetEmpireCapitalBuildingEntityId(state?.CapitalBuildingEntityId ?? 0);
            }

            private void Setup(Global.EmpirePlayerDataState state)
            {
                SetLocalPlayerEmpireEntityId(state?.EmpireEntityId ?? 0);
                SetIsLocalPlayerEmperor(state?.IsEmperor ?? false);
            }
        }

        [RishValueType]
        public struct ClaimStatusEmpireProps
        {
            public ulong entityId;
            public bool empireResearched;
            public ClaimMemberPermissionsCode localPlayerPermissions;
            public bool canInteract;

            public Action<Element> onOverlay;
            public EmpireInspectionEvent onEmpireInspection;
        }

        [RishValueType]
        public struct ClaimStatusEmpireState
        {
            public ulong empireEntityId;
            public RishString empireName;
            public ulong buildingEntityId;
            public ulong empireCapitalBuildingEntityId;
            public ulong localPlayerEmpireEntityId;
            public bool isLocalPlayerEmperor;
        }
    }
}