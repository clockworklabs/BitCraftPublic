using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class PlayerHousingModal
    {
        public partial class DirectoryList : RishElement<DirectoryListProps, DirectoryListState>, IMountingListener, IPropsListener<DirectoryListProps>
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.PlayerHousingState.OnInsert += PlayerHousingState_OnInsert;
                SpacetimeService.conn.Db.PlayerHousingState.OnDelete += PlayerHousingState_OnDelete;
                SpacetimeService.conn.Db.PlayerHousingState.OnUpdate += PlayerHousingState_OnUpdate;
                SpacetimeService.conn.Db.PermissionState.OnInsert += PermissionState_OnInsert;
                SpacetimeService.conn.Db.PermissionState.OnDelete += PermissionState_OnDelete;
                SpacetimeService.conn.Db.PermissionState.OnUpdate += PermissionState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.PlayerHousingState.OnInsert -= PlayerHousingState_OnInsert;
                SpacetimeService.conn.Db.PlayerHousingState.OnDelete -= PlayerHousingState_OnDelete;
                SpacetimeService.conn.Db.PlayerHousingState.OnUpdate -= PlayerHousingState_OnUpdate;
                SpacetimeService.conn.Db.PermissionState.OnInsert -= PermissionState_OnInsert;
                SpacetimeService.conn.Db.PermissionState.OnDelete -= PermissionState_OnDelete;
                SpacetimeService.conn.Db.PermissionState.OnUpdate -= PermissionState_OnUpdate;
            }

            void IPropsListener<DirectoryListProps>.PropsDidChange(DirectoryListProps? prev)
            {
                if (prev.HasValue && prev.Value.entityId == Props.entityId)
                {
                    var prevValue = prev.Value;
                    if (prevValue.entityId == Props.entityId && prevValue.empireEntityId == Props.empireEntityId && prevValue.canVisitOnly == Props.canVisitOnly && RishUtils.Compare(prevValue.claimEntityIds, Props.claimEntityIds)) return;
                }

                Setup();
            }
            void IPropsListener<DirectoryListProps>.PropsWillChange() { }

            protected override Element Render()
            {
                var children = new Children();
                foreach (var data in State.data)
                {
                    if (Props.search.IsEmpty || data.username.Contains(Props.search, StringComparison.OrdinalIgnoreCase))
                    {
                        children.Add(TenantTile.Create(
                            key: data.entityId,
                            buildingEntityId: Props.entityId,
                            entityId: data.entityId,
                            interaction: TenantTile.InteractionType.RequestVisit,
                            empireEntityId: Props.empireEntityId,
                            claimEntityIds: Props.claimEntityIds,
                            canExplorePermissions: true,
                            onNavigation: OnNavigation));
                    }
                }

                if (children.Count <= 0)
                {
                    return Empty.Create(className: "flex-grow-1", text: Props.search.IsEmpty ? "There are no houses you can request access to." : Props.canVisitOnly ? "You don't have visitor access to any house here. Try browsing the directory and requesting to visit a room of a friend." : "No houses found.");
                }

                return VScrollView.Create(
                    className: "flex-grow-1",
                    gap: 1,
                    elementsSize: 150,
                    children: children);
            }

            private void OnNavigation(NavigationRoute route, ulong entityId) => Props.onNavigation?.Invoke(route, entityId);

            private void PlayerHousingState_OnInsert(EventContext context, PlayerHousingState row)
            {
                if (row.EntranceBuildingEntityId != Props.entityId) return;

                AddHouse(row);
            }
            private void PlayerHousingState_OnDelete(EventContext context, PlayerHousingState row)
            {
                if (row.EntranceBuildingEntityId != Props.entityId) return;

                RemoveHouse(row);
            }
            private void PlayerHousingState_OnUpdate(EventContext context, PlayerHousingState oldRow, PlayerHousingState newRow)
            {
                if (oldRow.EntranceBuildingEntityId == newRow.EntranceBuildingEntityId) return;

                if (oldRow.EntranceBuildingEntityId == Props.entityId)
                {
                    RemoveHouse(oldRow);
                }
                else if (newRow.EntranceBuildingEntityId == Props.entityId)
                {
                    AddHouse(newRow);
                }
            }

            private void PermissionState_OnInsert(EventContext context, PermissionState row)
            {
                if (!AffectsLocalPlayer(row)) return;

                Setup();
            }
            private void PermissionState_OnDelete(EventContext context, PermissionState row)
            {
                if (!AffectsLocalPlayer(row)) return;

                Setup();
            }
            private void PermissionState_OnUpdate(EventContext context, PermissionState oldRow, PermissionState newRow)
            {
                if (!AffectsLocalPlayer(newRow)) return;

                Setup();
            }

            private void Setup()
            {
                using (ManagedContext.New())
                {
                    SetData(SpacetimeService.conn.Db.PlayerHousingState.EntranceBuildingEntityId.Filter(Props.entityId).Where(state => !AccessDenied(state)).Select(GetData).ToArray());
                }
            }

            private void AddHouse(PlayerHousingState state)
            {
                if (AccessDenied(state)) return;

                var entityId = state.EntityId;

                using (ManagedContext.New())
                {
                    var result = new RishList<HouseData>();
                    foreach (var data in State.data)
                    {
                        if (data.entityId == entityId) return;
                        result.Add(data);
                    }

                    result.Add(GetData(state));

                    SetData(result);
                }
            }

            private void RemoveHouse(PlayerHousingState state)
            {
                if (AccessDenied(state)) return;

                var entityId = state.EntityId;

                using (ManagedContext.New())
                {
                    var result = new RishList<HouseData>();
                    foreach (var data in State.data)
                    {
                        if (data.entityId == entityId) continue;
                        result.Add(data);
                    }

                    if (result.Count >= State.data.Count) return;

                    SetData(result);
                }
            }

            private bool AccessDenied(PlayerHousingState state)
            {
                if (state == null || state.EntityId == Player.LocalEntityId || (ulong)state.LockedUntil.MicrosecondsSinceUnixEpoch > (ulong)ServerTime.CurrentTime * 1000) return true;

                var playerPermissions = SpacetimeService.conn.Db.PermissionState.OrdainedAndAllowedEntityId.Filter((state.EntityId, Player.LocalEntityId)).FirstOrDefault();
                if (playerPermissions != null)
                {
                    var permission = (Permission)playerPermissions.Rank;
                    if (permission == Permission.OverrideNoAccess) return true;
                    if (permission != Permission.PendingVisitor) return false;
                }

                var hasPermission = false;
                foreach (var claimEntityId in Props.claimEntityIds)
                {
                    var claimPermissions = SpacetimeService.conn.Db.PermissionState.OrdainedAndAllowedEntityId.Filter((state.EntityId, claimEntityId)).FirstOrDefault();
                    if (claimPermissions != null)
                    {
                        var permission = (Permission)claimPermissions.Rank;
                        if (permission == Permission.OverrideNoAccess) return true;
                        if (permission != Permission.PendingVisitor)
                        {
                            hasPermission = true;
                        }
                    }
                }

                if (hasPermission) return false;

                if (Props.empireEntityId > 0)
                {
                    var empirePermissions = SpacetimeService.conn.Db.PermissionState.OrdainedAndAllowedEntityId.Filter((state.EntityId, Props.empireEntityId)).FirstOrDefault();
                    if (empirePermissions != null)
                    {
                        var permission = (Permission)empirePermissions.Rank;
                        if (permission == Permission.OverrideNoAccess) return true;
                        if (permission != Permission.PendingVisitor) return false;
                    }
                }

                if (Props.canVisitOnly)
                {
                    var everyonePermissions = SpacetimeService.conn.Db.PermissionState.OrdainedAndAllowedEntityId.Filter((state.EntityId, 0)).FirstOrDefault();
                    if (everyonePermissions != null)
                    {
                        var permission = (Permission)everyonePermissions.Rank;
                        if (permission == Permission.OverrideNoAccess) return true;
                        if (permission != Permission.PendingVisitor) return false;
                    }
                }

                return Props.canVisitOnly;
            }

            private bool AffectsLocalPlayer(PermissionState state)
            {
                if (state == null) return false;

                if (state.AllowedEntityId == Player.LocalEntityId) return true;
                if (state.AllowedEntityId == Props.empireEntityId) return true;
                foreach (var claimEntityId in Props.claimEntityIds)
                {
                    if (state.AllowedEntityId == claimEntityId) return true;
                }

                return false;
            }

            private static HouseData GetData(PlayerHousingState state)
            {
                var entityId = state.EntityId;
                var usernameState = Global.PlayerUsernameState.Get(entityId);
                return new HouseData { entityId = entityId, username = usernameState?.Username };
            }

            [RishValueType]
            public struct HouseData
            {
                public ulong entityId;
                public RishString username;
            }
        }

        [RishValueType]
        public struct DirectoryListProps
        {
            public ulong entityId;
            public ulong empireEntityId;
            public RishList<ulong> claimEntityIds;
            public RishString search;
            public bool canVisitOnly;

            [IgnoreComparison]
            public Action<NavigationRoute, ulong> onNavigation;
        }

        [RishValueType]
        public struct DirectoryListState
        {
            public RishList<DirectoryList.HouseData> data;
        }
    }
}