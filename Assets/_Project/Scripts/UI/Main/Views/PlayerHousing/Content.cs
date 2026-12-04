using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class PlayerHousingModal
    {
        public enum NavigationRoute { Home, Directory, Manage, Permissions, VisitorsRequests }

        public partial class Content : RishElement<ContentProps, ContentState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.BuildingState.OnUpdate += BuildingState_OnUpdate;
                SpacetimeService.conn.Db.ClaimState.OnUpdate += ClaimState_OnUpdate;
                SpacetimeService.conn.Db.ClaimMemberState.OnInsert += ClaimMemberState_OnInsert;
                SpacetimeService.conn.Db.ClaimMemberState.OnDelete += ClaimMemberState_OnDelete;
                SpacetimeService.conn.Db.ClaimMemberState.OnUpdate += ClaimMemberState_OnUpdate;
                SpacetimeService.conn.Db.EmpirePlayerDataState.OnInsert += EmpirePlayerDataState_OnInsert;
                SpacetimeService.conn.Db.EmpirePlayerDataState.OnDelete += EmpirePlayerDataState_OnDelete;
                SpacetimeService.conn.Db.EmpirePlayerDataState.OnDelete += EmpirePlayerDataState_OnDelete;
                SpacetimeService.conn.Db.PlayerHousingState.OnInsert += PlayerHousingState_OnInsert;
                SpacetimeService.conn.Db.PlayerHousingState.OnDelete += PlayerHousingState_OnDelete;
                SpacetimeService.conn.Db.PlayerHousingState.OnUpdate += PlayerHousingState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.BuildingState.OnUpdate -= BuildingState_OnUpdate;
                SpacetimeService.conn.Db.ClaimState.OnUpdate -= ClaimState_OnUpdate;
                SpacetimeService.conn.Db.ClaimMemberState.OnInsert -= ClaimMemberState_OnInsert;
                SpacetimeService.conn.Db.ClaimMemberState.OnDelete -= ClaimMemberState_OnDelete;
                SpacetimeService.conn.Db.ClaimMemberState.OnUpdate -= ClaimMemberState_OnUpdate;
                SpacetimeService.conn.Db.EmpirePlayerDataState.OnInsert -= EmpirePlayerDataState_OnInsert;
                SpacetimeService.conn.Db.EmpirePlayerDataState.OnDelete -= EmpirePlayerDataState_OnDelete;
                SpacetimeService.conn.Db.EmpirePlayerDataState.OnDelete -= EmpirePlayerDataState_OnDelete;
                SpacetimeService.conn.Db.PlayerHousingState.OnInsert -= PlayerHousingState_OnInsert;
                SpacetimeService.conn.Db.PlayerHousingState.OnDelete -= PlayerHousingState_OnDelete;
                SpacetimeService.conn.Db.PlayerHousingState.OnUpdate -= PlayerHousingState_OnUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                Setup(BuildingState.Get(Props.entityId));
                SetOccupiedSlotsCount(SpacetimeService.conn.Db.PlayerHousingState.EntranceBuildingEntityId.Filter(Props.entityId).Count());
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => State.navigationRoute switch
            {
                NavigationRoute.Home => Home.Create(
                    entityId: Props.entityId,
                    canEvict: State.canEvict,
                    totalSlotsCount: State.totalSlotsCount,
                    occupiedSlotsCount: State.occupiedSlotsCount,
                    empireEntityId: State.empireEntityId,
                    claimEntityIds: State.claimEntityIds,
                    onNavigation: Navigate,
                    onOverlay: OnOverlay),
                NavigationRoute.Directory => Directory.Create(
                    entityId: Props.entityId,
                    empireEntityId: State.empireEntityId,
                    claimEntityIds: State.claimEntityIds,
                    onNavigation: Navigate),
                NavigationRoute.Manage => Manage.Create(
                    entityId: Props.entityId,
                    occupiedSlotsCount: State.occupiedSlotsCount,
                    totalSlotsCount: State.totalSlotsCount,
                    incomePerTenant: State.incomePerTenant,
                    onNavigation: Navigate,
                    onOverlay: OnOverlay),
                NavigationRoute.Permissions => Permissions.Create(
                    entityId: State.navigationEntityId,
                    empireEntityId: State.empireEntityId,
                    claimEntityIds: State.claimEntityIds,
                    onNavigation: Navigate),
                NavigationRoute.VisitorsRequests => VisitorRequests.Create(onNavigation: Navigate),
            };

            private void Navigate(NavigationRoute route) => Navigate(route, 0);
            private void Navigate(NavigationRoute route, ulong entityId)
            {
                SetNavigationRoute(route);
                SetNavigationEntityId(entityId);
            }

            private void BuildingState_OnUpdate(EventContext context, BuildingState oldRow, BuildingState newRow)
            {
                if (newRow.EntityId != Props.entityId) return;

                Setup(newRow);
            }
            private void ClaimState_OnUpdate(EventContext context, ClaimState oldRow, ClaimState newRow)
            {
                if (newRow.EntityId != State.claimEntityId) return;

                Setup(newRow);
            }
            private void ClaimMemberState_OnInsert(EventContext context, ClaimMemberState row)
            {
                if (row.PlayerEntityId != Player.LocalEntityId) return;

                AddClaim(row.ClaimEntityId);

                if (row.ClaimEntityId != State.claimEntityId) return;

                SetupClaimOwnership(row);
            }
            private void ClaimMemberState_OnDelete(EventContext context, ClaimMemberState row)
            {
                if (row.PlayerEntityId != Player.LocalEntityId) return;

                RemoveClaim(row.ClaimEntityId);

                if (row.ClaimEntityId != State.claimEntityId) return;

                SetupClaimOwnership((ClaimMemberState)null);
            }
            private void ClaimMemberState_OnUpdate(EventContext context, ClaimMemberState oldRow, ClaimMemberState newRow)
            {
                if (newRow.PlayerEntityId != Player.LocalEntityId) return;

                if (oldRow.ClaimEntityId != newRow.ClaimEntityId)
                {
                    RemoveClaim(oldRow.ClaimEntityId);
                    AddClaim(newRow.ClaimEntityId);
                }

                if (newRow.ClaimEntityId != State.claimEntityId) return;

                SetupClaimOwnership(newRow);
            }
            private void EmpirePlayerDataState_OnInsert(EventContext context, EmpirePlayerDataState row)
            {
                if (row.EntityId != Player.LocalEntityId) return;

                Setup(row);
            }
            private void EmpirePlayerDataState_OnDelete(EventContext context, EmpirePlayerDataState row)
            {
                if (row.EntityId != Player.LocalEntityId) return;

                Setup((EmpirePlayerDataState)null);
            }
            private void EmpirePlayerDataState_OnUpdate(EventContext context, EmpirePlayerDataState oldRow, EmpirePlayerDataState newRow)
            {
                if (newRow.EntityId != Player.LocalEntityId) return;

                Setup(newRow);
            }
            private void PlayerHousingState_OnInsert(EventContext context, PlayerHousingState row)
            {
                if (row.EntranceBuildingEntityId != Props.entityId) return;

                SetOccupiedSlotsCount(State.occupiedSlotsCount + 1);
            }
            private void PlayerHousingState_OnDelete(EventContext context, PlayerHousingState row)
            {
                if (row.EntranceBuildingEntityId != Props.entityId) return;

                SetOccupiedSlotsCount(State.occupiedSlotsCount - 1);
            }
            private void PlayerHousingState_OnUpdate(EventContext context, PlayerHousingState oldRow, PlayerHousingState newRow)
            {
                var oldEntranceBuildingEntityId = oldRow.EntranceBuildingEntityId;
                var newEntranceBuildingEntityId = newRow.EntranceBuildingEntityId;
                if (oldEntranceBuildingEntityId == newEntranceBuildingEntityId) return;

                if (oldEntranceBuildingEntityId == Props.entityId)
                {
                    SetOccupiedSlotsCount(State.occupiedSlotsCount - 1);
                }
                else if (newEntranceBuildingEntityId == Props.entityId)
                {
                    SetOccupiedSlotsCount(State.occupiedSlotsCount + 1);
                }
            }

            private void Setup(BuildingState state)
            {
                var totalSlotsCount = 0;
                var incomePerTenant = 0;
                if (BuildingDesc.TryGet(state?.BuildingDescriptionId ?? 0, out var desc))
                {
                    foreach (var function in desc.Functions)
                    {
                        totalSlotsCount = function.HousingSlots;
                        if (totalSlotsCount <= 0) continue;
                        incomePerTenant = (int)function.HousingIncome;
                        break;
                    }
                }
                SetTotalSlotsCount(totalSlotsCount);
                SetIncomePerTenant(incomePerTenant);
                var claimEntityId = state?.ClaimEntityId ?? 0;
                var dirty = claimEntityId != State.claimEntityId;
                if (!dirty) return;

                SetClaimEntityId(claimEntityId);
                var claimState = ClaimState.Get(claimEntityId);
                Setup(claimState);
                SetupClaimOwnership(claimState.GetMemberEntry(Player.LocalEntityId));
            }

            private void Setup(ClaimState state) => SetIsClaimOwner(state?.OwnerPlayerEntityId == Player.LocalEntityId);

            private void SetupClaimOwnership(ClaimMemberState state) => SetIsClaimCoOwner(state?.CoOwnerPermission ?? false);
            private void Setup(EmpirePlayerDataState state) => SetEmpireEntityId(state?.EmpireEntityId ?? 0);

            private void AddClaim(ulong entityId)
            {
                using (ManagedContext.New())
                {
                    var ids = new RishList<ulong>();
                    foreach (var other in State.claimEntityIds)
                    {
                        if (other == entityId) return;
                        ids.Add(other);
                    }

                    ids.Add(entityId);

                    SetClaimEntityIds(ids);
                }
            }
            private void RemoveClaim(ulong entityId)
            {
                using (ManagedContext.New())
                {
                    var ids = new RishList<ulong>();
                    foreach (var other in State.claimEntityIds)
                    {
                        if (other == entityId) continue;
                        ids.Add(other);
                    }

                    if (ids.Count >= State.claimEntityIds.Count) return;

                    SetClaimEntityIds(ids);
                }
            }

            private void OnOverlay(Element content) => Props.onOverlay?.Invoke(content);
        }


        [RishValueType]
        public struct ContentProps
        {
            public ulong entityId;

            [IgnoreComparison]
            public Action onPermissions;

            [IgnoreComparison]
            public Action<Element> onOverlay;
        }

        [RishValueType]
        public struct ContentState
        {
            public ulong claimEntityId;
            public bool isClaimOwner;
            public bool isClaimCoOwner;
            public int totalSlotsCount;
            public int incomePerTenant;
            public int occupiedSlotsCount;

            public ulong empireEntityId;
            public RishList<ulong> claimEntityIds;

            public NavigationRoute navigationRoute;
            public ulong navigationEntityId;

            public bool canEvict => isClaimOwner || isClaimCoOwner;
        }
    }
}