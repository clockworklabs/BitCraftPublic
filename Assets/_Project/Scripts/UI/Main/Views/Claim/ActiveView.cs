using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class ClaimModalView
    {
        public enum Tabs
        {
            Status,
            Members,
            Rentals,
            Recruit,
            Count
        }

        public partial class ActiveView : RishElement<ActiveViewProps, ActiveViewState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.ClaimState.OnUpdate += OnClaimDescriptionUpdate;
                SpacetimeService.conn.Db.ClaimLocalState.OnUpdate += OnClaimLocalStateUpdate;
                SpacetimeService.conn.Db.ClaimTechState.OnUpdate += OnClaimTechUpdate;
                SpacetimeService.conn.Db.RentState.OnUpdate += OnRentStateUpdate;
                SpacetimeService.conn.Db.ClaimMemberState.OnUpdate += ClaimMemberState_OnUpdate;
                SpacetimeService.conn.Db.ClaimMemberState.OnInsert += ClaimMemberState_OnInsert;
                SpacetimeService.conn.Db.ClaimMemberState.OnDelete += ClaimMemberState_OnDelete;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.ClaimState.OnUpdate -= OnClaimDescriptionUpdate;
                SpacetimeService.conn.Db.ClaimLocalState.OnUpdate -= OnClaimLocalStateUpdate;
                SpacetimeService.conn.Db.ClaimTechState.OnUpdate -= OnClaimTechUpdate;
                SpacetimeService.conn.Db.RentState.OnUpdate -= OnRentStateUpdate;
                SpacetimeService.conn.Db.ClaimMemberState.OnUpdate -= ClaimMemberState_OnUpdate;
                SpacetimeService.conn.Db.ClaimMemberState.OnInsert -= ClaimMemberState_OnInsert;
                SpacetimeService.conn.Db.ClaimMemberState.OnDelete -= ClaimMemberState_OnDelete;
            }

            void IPropsListener.PropsDidChange()
            {
                SetupClaimState(ClaimState.Get(Props.claimEntityId));
                SetupClaimTechState(ClaimTechState.Get(Props.claimEntityId));
                SetupRentState(RentState.Get(Props.claimEntityId));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                var tabs = CreateTabs(out var titles);
                if (tabs.Count <= 0) return Element.Null;

                var screens = new Children();
                for (int i = 0, n = tabs.Count; i < n; i++)
                {
                    screens.Add(VStack.Create(
                        key: (ulong)i,
                        className: "flex-grow-1",
                        gap: 4,
                        children: new Children
                        {
                            SmallTabs.Create(index: i, tabs: titles),
                            tabs[i].content
                        }));
                }

                return VStack.Create(
                    gap: 4,
                    children: new Children
                    {
                        ClaimStatus.Create(
                            entityId: Props.claimEntityId,
                            tier: Mathf.Max(State.tier, 1),
                            empireResearched: State.empireResearched,
                            localPlayerPermissions: State.localPlayerPermissions,
                            onOverlay: SappyProps.OnOverlay,
                            onEmpireInspection: SappyProps.OnEmpireInspection,
                            canInteract: Props.buildingEntityId > 0),
                        VStack.Create(
                            className: "claim-active-claim-view",
                            gap: 2,
                            children: new Children
                            {
                                HStack.Create(
                                    gap: 1,
                                    className: "align-items-center",
                                    children: new Children
                                    {
                                        StatLabel.Create(key: 2, icon: BasicIcons.Hexagon, label: $"{{0}}/{{1}}|~{State.tilesCount}|~{State.tilesMax}"),
                                        StatLabel.Create(key: 3, icon: BasicIcons.User, label: $"{{0}}/{{1}}|~{State.membersCount}|~{State.membersMax}"),
                                        StatLabel.Create(key: 4, icon: BasicIcons.House, label: $"{{0}}/{{1}}|~{State.housingOccupied}|~{State.housingMax}"),
                                        StatLabel.Create(key: 5, icon: BasicIcons.Supplies, label: $"{{0}}/{{1}}|~{State.suppliesCount}|~{State.suppliesMax}"),
                                    }),
                                TabNavigator.Create(
                                    index: State.tabIndex,
                                    screens: screens,
                                    onNavigation: SetTabIndex)
                            })
                    });
            }

            [RequiresManagedContext]
            private RishList<SmallTab> CreateTabs(out RishList<SmallTabTitle> titles)
            {
                var tabs = new RishList<SmallTab>();
                titles = new RishList<SmallTabTitle>();

                for (int i = 0, n = (int)Tabs.Count; i < n; i++)
                {
                    var tab = (Tabs)i;
                    //Remove when we re-enable rentals
                    if (tab == Tabs.Rentals && State.localPlayerPermissions <= ClaimMemberPermissionsCode.CoOwner)
                    {
                        continue;
                    }

                    var title = GetTabName(i);
                    titles.Add(title);

                    tabs.Add(new SmallTab
                    {
                        title = title,
                        content = tab switch
                        {
                            Tabs.Status => ClaimStatusTab.Create(
                                claimEntityId: Props.claimEntityId,
                                claimOwnerEntityId: State.claimOwnerEntityId,
                                buildingEntityId: Props.buildingEntityId,
                                tier: State.tier,
                                membersCount: State.membersCount,
                                membersMax: State.membersMax,
                                tilesCount: State.tilesCount,
                                tilesMax: State.tilesMax,
                                suppliesCount: State.suppliesCount,
                                suppliesMax: State.suppliesMax,
                                suppliesPurchaseThreshold: State.suppliesPurchaseThreshold,
                                suppliesPurchasePrice: State.suppliesPurchasePrice,
                                treasury: State.treasury,
                                housingOccupied: State.housingOccupied,
                                housingMax: State.housingMax,
                                localPlayerPermissions: State.localPlayerPermissions,
                                onOverlay: SappyProps.OnOverlay),
                            Tabs.Members => ClaimMembersTab.Create(
                                claimEntityId: Props.claimEntityId,
                                localPlayerPermissions: State.localPlayerPermissions,
                                membersCount: State.membersCount,
                                membersMax: State.membersMax,
                                onOverlay: SappyProps.OnOverlay),
                            Tabs.Rentals => ClaimRentalsTab.Create(
                                claimEntityId: Props.claimEntityId,
                                localPlayerPermissions: State.localPlayerPermissions,
                                navigateAction: Sappy.Navigate,
                                onOverlay: SappyProps.OnOverlay),
                            Tabs.Recruit => ClaimRecruitmentTab.Create(
                                claimEntityId: Props.claimEntityId,
                                localPlayerPermissions: State.localPlayerPermissions,
                                onOverlay: SappyProps.OnOverlay)
                        }
                    });
                }

                return tabs;
            }

            private static string GetTabName(int index) => GetTabName((Tabs)index);
            private static string GetTabName(Tabs tab) => tab switch
            {
                Tabs.Status => "Status",
                Tabs.Members => "Members",
                Tabs.Rentals => "Treasury", //Change back to Rentals when we re-enable rentals
                Tabs.Recruit => "Recruit",
                _ => throw new ArgumentOutOfRangeException(nameof(tab), tab, null)
            };

            private void OnClaimDescriptionUpdate(EventContext dbEvent, ClaimState oldValue, ClaimState newValue)
            {
                if (newValue.EntityId != Props.claimEntityId) return;

                SetupClaimState(newValue);
                SetupClaimTechState(ClaimTechState.Get(Props.claimEntityId));
            }

            private void OnClaimLocalStateUpdate(EventContext dbEvent, ClaimLocalState oldValue, ClaimLocalState newValue)
            {
                if (newValue.EntityId != Props.claimEntityId) return;

                SetupClaimState(ClaimState.Get(newValue.EntityId));
            }

            private void OnClaimTechUpdate(EventContext dbEvent, ClaimTechState oldValue, ClaimTechState newValue)
            {
                if (newValue.EntityId != Props.claimEntityId) return;

                SetupClaimTechState(newValue);
            }

            private void OnRentStateUpdate(EventContext dbEvent, RentState oldValue, RentState newValue)
            {
                if (newValue.ClaimEntityId != Props.claimEntityId) return;

                SetupRentState(newValue);
            }

            private void ClaimMemberState_OnUpdate(EventContext context, ClaimMemberState oldRow, ClaimMemberState newRow)
            {
                OnEditMember(newRow);
            }

            private void ClaimMemberState_OnDelete(EventContext context, ClaimMemberState row)
            {
                OnEditMember(row);
            }

            private void ClaimMemberState_OnInsert(EventContext context, ClaimMemberState row)
            {
                OnEditMember(row);
            }

            private void OnEditMember(ClaimMemberState row)
            {
                if (row.PlayerEntityId == Player.LocalEntityId)
                {
                    var claim = ClaimState.Get(Props.claimEntityId);
                    var permissions = ClaimModalCommon.GetClaimMemberPermissions(row, claim);
                    SetLocalPlayerPermissions(permissions);
                }
            }

            private void SetupClaimState(ClaimState state)
            {
                var local = state?.LocalState;
                SetClaimOwnerEntityId(state?.OwnerPlayerEntityId ?? 0);
                SetMembersCount(state?.Members.Count() ?? 0);
                SetTilesCount(local?.NumTiles ?? 0);
                SetSuppliesCount(UnityEngine.Mathf.RoundToInt(local?.Supplies ?? 0));
                SetSuppliesPurchaseThreshold((int)(local?.SuppliesPurchaseThreshold ?? 0));
                SetSuppliesPurchasePrice(local?.SuppliesPurchasePrice ?? 0f);
                SetTreasury(local?.Treasury ?? 0);
                SetLocalPlayerPermissions(state?.GetClaimMemberPermissions(Player.LocalEntityId) ?? ClaimMemberPermissionsCode.None);
            }

            private void SetupClaimTechState(ClaimTechState state)
            {
                SetTier(state?.DisplayTier ?? 1);
                SetTilesMax(state?.MaxTiles ?? 0);
                SetMembersMax(state?.MaxMembers ?? 0);
                SetSuppliesMax(state?.MaxSupplies ?? 0);
                SetEmpireResearched(state?.EmpireCompatible ?? false);
            }

            private async void SetupRentState(RentState state)
            {
                if (state == null)
                {
                    SetHousingOccupied(0);
                    SetHousingMax(0);
                    return;
                }

                var rentals = await SpacetimeService.conn.Db.RentState.RemoteQuery($"WHERE claim_entity_id = {Props.claimEntityId}");
                var openList = rentals.Sum(r => (r.Active && r.WhiteList.Count == 0) ? 1 : 0);

                SetHousingOccupied(openList);
                SetHousingMax(rentals.Length);
            }

            [SapTarget]
            private void Navigate(Tabs tab) => SetTabIndex((int)tab);
        }

        [RishValueType]
        public struct ActiveViewProps
        {
            public ulong claimEntityId;
            public ulong buildingEntityId;

            public Action<Element> onOverlay;
            public EmpireInspectionEvent onEmpireInspection;
        }

        [RishValueType]
        public struct ActiveViewState
        {
            public ulong claimOwnerEntityId;

            public int tier;
            public int membersCount;
            public int membersMax;
            public int tilesCount;
            public int tilesMax;
            public int suppliesCount;
            public int suppliesMax;
            public int suppliesPurchaseThreshold;
            public float suppliesPurchasePrice;
            public uint treasury;

            public int housingOccupied;
            public int housingMax;

            public ClaimMemberPermissionsCode localPlayerPermissions;

            public int tabIndex;
            public bool empireResearched;
        }
    }
}