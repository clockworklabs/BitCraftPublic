using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class PlayerHousingModal
    {
        public partial class Permissions : RishElement<PermissionsProps, PermissionsState>, IPropsListener<PermissionsProps>
        {
            void IPropsListener<PermissionsProps>.PropsDidChange(PermissionsProps? prev)
            {
                if (Props.entityId == 0 || Props.entityId == Player.LocalEntityId)
                {
                    SetPlayerPermission(Permission.Owner);
                }
                else
                {
                    SpacetimeService.conn.Db.PermissionState.OnInsert += PermissionState_OnInsert;
                    SpacetimeService.conn.Db.PermissionState.OnDelete += PermissionState_OnDelete;
                    SpacetimeService.conn.Db.PermissionState.OnUpdate += PermissionState_OnUpdate;
                    bool setupPlayerPermission;
                    bool setupClaimPermission;
                    bool setupEmpirePermission;
                    bool setupEveryonePermission;
                    if (prev.HasValue)
                    {
                        var prevValue = prev.Value;
                        if (prevValue.entityId != Props.entityId)
                        {
                            setupPlayerPermission = true;
                            setupClaimPermission = true;
                            setupEmpirePermission = true;
                            setupEveryonePermission = true;
                        }
                        else
                        {
                            setupPlayerPermission = false;
                            setupEveryonePermission = false;
                            setupEmpirePermission = prevValue.empireEntityId != Props.empireEntityId;
                            setupClaimPermission = RishUtils.Compare(prevValue.claimEntityIds, Props.claimEntityIds);
                        }
                    }
                    else
                    {
                        setupPlayerPermission = true;
                        setupClaimPermission = true;
                        setupEmpirePermission = true;
                        setupEveryonePermission = true;
                    }

                    if (setupPlayerPermission)
                    {
                        SetPlayerPermission(null);
                        Setup(SpacetimeService.conn.Db.PermissionState.OrdainedAndAllowedEntityId.Filter((Props.entityId, Player.LocalEntityId)).FirstOrDefault());
                    }
                    if (setupEmpirePermission)
                    {
                        SetEmpirePermission(null);
                        Setup(SpacetimeService.conn.Db.PermissionState.OrdainedAndAllowedEntityId.Filter((Props.entityId, Props.empireEntityId)).FirstOrDefault());
                    }
                    if (setupClaimPermission)
                    {
                        SetClaimPermissions(RishList<(ulong, Permission)>.Null);
                        foreach (var entityId in Props.claimEntityIds)
                        {
                            Setup(SpacetimeService.conn.Db.PermissionState.OrdainedAndAllowedEntityId.Filter((Props.entityId, entityId)).FirstOrDefault());
                        }
                    }
                    if (setupEveryonePermission)
                    {
                        SetEveryonePermission(null);
                        Setup(SpacetimeService.conn.Db.PermissionState.OrdainedAndAllowedEntityId.Filter((Props.entityId, 0)).FirstOrDefault());
                    }
                }
            }
            void IPropsListener<PermissionsProps>.PropsWillChange()
            {
                if (Props.entityId != 0 && Props.entityId != Player.LocalEntityId)
                {
                    SpacetimeService.conn.Db.PermissionState.OnInsert -= PermissionState_OnInsert;
                    SpacetimeService.conn.Db.PermissionState.OnDelete -= PermissionState_OnDelete;
                    SpacetimeService.conn.Db.PermissionState.OnUpdate -= PermissionState_OnUpdate;
                }
            }

            protected override Element Render()
            {
                var entityId = Props.entityId > 0 ? Props.entityId : Player.LocalEntityId;

                var isOwner = State.permission == Permission.Owner;
                var isCoOwner = isOwner || State.permission == Permission.CoOwner;

                return VStack.Create(
                    className: "flex-grow-1",
                    gap: 3,
                    children: new Children
                    {
                        HStack.Create(
                            className: "align-items-center",
                            gap: 2,
                            children: new Children
                            {
                                SmallButton.Create(action: GoBack, icon: BasicIcons.ChevronLeft),
                                H4.Create(className: "flex-grow-1", text: "Edit Permissions"),
                                Info.Create(
                                    side: Info.TooltipSide.Right,
                                    tooltipContent: VStack.Create(
                                        className: "text-left",
                                        gap: 3,
                                        children: new Children
                                        {
                                            H6.Create(text: "Permissions"),
                                            P.Create(text: "Permissions can be set with varying levels of specificity, from narrow (Player) to broad (Everyone). The order of precedence is:"),
                                            HStack.Create(
                                                gap: 2,
                                                children: new Children
                                                {
                                                    IconLabel.Create(className: "player-housing-permission-tooltip-label", iconSize: 1, label: "Player"),
                                                    P.Create(className: "alpha-70", text: "A single player")
                                                }),
                                            HStack.Create(
                                                gap: 2,
                                                children: new Children
                                                {
                                                    IconLabel.Create(className: "player-housing-permission-tooltip-label", iconSize: 1, label: "Settlement"),
                                                    P.Create(className: "alpha-70", text: "Everyone in a settlement\nComing soon")
                                                }),
                                            HStack.Create(
                                                gap: 2,
                                                children: new Children
                                                {
                                                    IconLabel.Create(className: "player-housing-permission-tooltip-label", iconSize: 1, label: "Empire"),
                                                    P.Create(className: "alpha-70", text: "Everyone in an empire\nComing soon")
                                                }),
                                            HStack.Create(
                                                gap: 2,
                                                children: new Children
                                                {
                                                    IconLabel.Create(className: "player-housing-permission-tooltip-label", iconSize: 1, label: "Everyone"),
                                                    P.Create(className: "alpha-70", text: "Everyone")
                                                }),
                                            P.Create(text: "More specific permissions always override broader ones.")
                                        }))
                            }),
                        VScrollView.Create(
                            className: "flex-grow-1",
                            gap: 1,
                            children: new Children
                            {
                                PermissionRole.Create(entityId: entityId, permission: Permission.Owner, canEdit: false),
                                PermissionRole.Create(entityId: entityId, permission: Permission.CoOwner, canEdit: isOwner),
                                PermissionRole.Create(entityId: entityId, permission: Permission.Build, canEdit: isCoOwner),
                                PermissionRole.Create(entityId: entityId, permission: Permission.Inventory, canEdit: isCoOwner),
                                PermissionRole.Create(entityId: entityId, permission: Permission.Visitor, canEdit: isCoOwner),
                                isCoOwner ? PermissionRole.Create(entityId: entityId, permission: Permission.OverrideNoAccess, canEdit: true) : Element.Null
                            })
                    });
            }

            private void GoBack() => Props.onNavigation?.Invoke(NavigationRoute.Home);

            private void PermissionState_OnInsert(EventContext context, PermissionState row)
            {
                if (row.OrdainedEntityId != Props.entityId) return;

                var entityId = row.AllowedEntityId;
                if (entityId == 0 || entityId == Props.empireEntityId || entityId == Player.LocalEntityId || Props.claimEntityIds.Contains(entityId))
                {
                    Setup(row);
                }
            }
            private void PermissionState_OnDelete(EventContext context, PermissionState row)
            {
                if (row.OrdainedEntityId != Props.entityId || row.AllowedEntityId != Player.LocalEntityId) return;

                var entityId = row.AllowedEntityId;
                if (entityId == 0)
                {
                    SetEveryonePermission(null);
                }
                else if (entityId == Props.empireEntityId)
                {
                    SetEmpirePermission(null);
                }
                else if (entityId == Player.LocalEntityId)
                {
                    SetEmpirePermission(null);
                }
                else if (Props.claimEntityIds.Contains(entityId))
                {
                    using (ManagedContext.New())
                    {
                        var result = new RishList<(ulong, Permission)>();
                        foreach (var other in State.claimPermissions)
                        {
                            if (other.Item1 == entityId) continue;
                            result.Add(other);
                        }

                        SetClaimPermissions(result);
                    }
                }

                Setup((PermissionState)null);
            }
            private void PermissionState_OnUpdate(EventContext context, PermissionState oldRow, PermissionState newRow)
            {
                if (newRow.OrdainedEntityId != Props.entityId || oldRow.Rank == newRow.Rank) return;

                var entityId = newRow.AllowedEntityId;
                if (entityId == 0 || entityId == Props.empireEntityId || entityId == Player.LocalEntityId || Props.claimEntityIds.Contains(entityId))
                {
                    Setup(newRow);
                }
            }

            private void Setup(PermissionState state)
            {
                if (state == null) return;
                var permission = (Permission)state.Rank;
                switch ((PermissionGroup)state.Group)
                {
                    case PermissionGroup.Player:
                        SetPlayerPermission(permission);
                        break;
                    case PermissionGroup.Claim:
                        var entityId = state.AllowedEntityId;
                        using (ManagedContext.New())
                        {
                            var result = new RishList<(ulong, Permission)>();
                            foreach (var other in State.claimPermissions)
                            {
                                if (other.Item1 == entityId) continue;
                                result.Add(other);
                            }

                            result.Add((entityId, permission));
                            SetClaimPermissions(result);
                        }
                        break;
                    case PermissionGroup.Empire:
                        SetEmpirePermission(permission);
                        break;
                    case PermissionGroup.Everyone:
                        SetEveryonePermission(permission);
                        break;
                }
            }
        }

        [RishValueType]
        public struct PermissionsProps
        {
            public ulong entityId;

            public ulong empireEntityId;
            public RishList<ulong> claimEntityIds;

            [IgnoreComparison]
            public Action<NavigationRoute> onNavigation;
        }

        [RishValueType]
        public struct PermissionsState
        {
            public Permission? playerPermission;
            public RishList<(ulong, Permission)> claimPermissions;
            public Permission? empirePermission;
            public Permission? everyonePermission;

            public Permission? permission
            {
                get
                {
                    if (playerPermission.HasValue) return playerPermission.Value;
                    if (claimPermissions.Count > 0)
                    {
                        var mostRestrictivePermission = Permission.OverrideNoAccess;
                        foreach (var (_, permission) in claimPermissions)
                        {
                            if (permission == Permission.PendingVisitor) continue;
                            if (permission < mostRestrictivePermission)
                            {
                                mostRestrictivePermission = permission;
                            }
                            if (permission == Permission.Visitor) break;
                        }
                        return mostRestrictivePermission;
                    }
                    return empirePermission ?? everyonePermission;
                }
            }
        }
    }
}