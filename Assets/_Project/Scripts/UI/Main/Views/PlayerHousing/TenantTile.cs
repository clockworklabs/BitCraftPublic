using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Roots;
using Unity.Entities;

namespace BitCraft.UI.Randy
{
    public partial class PlayerHousingModal
    {
        public partial class TenantTile : RishElement<TenantTileProps, TenantTileState>, IMountingListener, IPropsListener<TenantTileProps>
        {
            public enum InteractionType { Visit, RequestVisit, Manage }

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.global.Db.PlayerUsernameState.OnUpdate += PlayerUsernameState_OnUpdate;
                SpacetimeService.conn.Db.PlayerHousingEvictPlayerTimer.OnInsert += PlayerHousingEvictPlayerTimer_OnInsert;
                SpacetimeService.conn.Db.PlayerHousingEvictPlayerTimer.OnDelete += PlayerHousingEvictPlayerTimer_OnDelete;
                SpacetimeService.conn.Db.PlayerHousingEvictPlayerTimer.OnUpdate += PlayerHousingEvictPlayerTimer_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.global.Db.PlayerUsernameState.OnUpdate -= PlayerUsernameState_OnUpdate;
                SpacetimeService.conn.Db.PlayerHousingEvictPlayerTimer.OnInsert -= PlayerHousingEvictPlayerTimer_OnInsert;
                SpacetimeService.conn.Db.PlayerHousingEvictPlayerTimer.OnDelete -= PlayerHousingEvictPlayerTimer_OnDelete;
                SpacetimeService.conn.Db.PlayerHousingEvictPlayerTimer.OnUpdate -= PlayerHousingEvictPlayerTimer_OnUpdate;
            }

            void IPropsListener<TenantTileProps>.PropsDidChange(TenantTileProps? prev)
            {
                if (Props.entityId != Player.LocalEntityId)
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
                else
                {
                    SetPlayerPermission(Permission.Owner);
                }
                Setup(Global.PlayerUsernameState.Get(Props.entityId));
                Setup(PlayerHousingEvictPlayerTimer.GetByPlayer(Props.entityId));
            }
            void IPropsListener<TenantTileProps>.PropsWillChange()
            {
                if (Props.entityId != Player.LocalEntityId)
                {
                    SpacetimeService.conn.Db.PermissionState.OnInsert -= PermissionState_OnInsert;
                    SpacetimeService.conn.Db.PermissionState.OnDelete -= PermissionState_OnDelete;
                    SpacetimeService.conn.Db.PermissionState.OnUpdate -= PermissionState_OnUpdate;
                }
            }

            protected override Element Render()
            {
                var permission = State.permission;
                if (Props.interaction != InteractionType.Manage && permission is Permission.OverrideNoAccess) return Element.Null;

                string interactionLabel;
                bool disabled;
                switch (Props.interaction)
                {
                    case InteractionType.Visit:
                        interactionLabel = null;
                        disabled = false;
                        break;
                    case InteractionType.RequestVisit:
                        disabled = permission is Permission.PendingVisitor;
                        interactionLabel = disabled ? "Requested" : !permission.HasValue ? "Request Visit" : null;
                        break;
                    case InteractionType.Manage:
                        interactionLabel = State.underEviction ? null : "Evict";
                        disabled = Props.entityId == Player.LocalEntityId;
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }

                var content = InteractableSimpleContainer.Create(
                    className: "player-housing-tenant-tile",
                    action: OnAction,
                    disabled: disabled,
                    content: Div.Create(
                        className: "absolute-fill",
                        children: new Children
                        {
                            HStack.Create(
                                className: new ClassName
                                {
                                    "absolute-fill",
                                    "justify-content-between"
                                },
                                children: new Children
                                {
                                    Image.Create(
                                        className: new ClassName
                                        {
                                            "player-housing-tenant-rtl",
                                            "themed",
                                            "tint-azure--10"
                                        },
                                        spriteAddress: "UI/housing-tenant-rtl-left"),
                                    Image.Create(
                                        className: new ClassName
                                        {
                                            "player-housing-tenant-rtl",
                                            "themed",
                                            "tint-azure--10"
                                        },
                                        spriteAddress: "UI/housing-tenant-rtl-right")
                                }),
                            HStack.Create(
                                className: new ClassName
                                {
                                    "flex-grow-1",
                                    "align-items-center",
                                    "px-4"
                                },
                                gap: 3,
                                children: new Children
                                {
                                    // TODO: Portrait,
                                    VStack.Create(
                                        className: "flex-grow-1",
                                        gap: 2,
                                        children: new Children
                                        {
                                            H6.Create(text: $"{{0}}'s House|~{State.username}"),
                                            permission is null or Permission.PendingVisitor
                                                ? Element.Null
                                                : IconLabel.Create(
                                                    className: "alpha-70",
                                                    icon: permission.Value.GetIcon(),
                                                    label: permission.Value.GetName(),
                                                    iconSize: 1)
                                        }),
                                    State.underEviction
                                        ? EvictionCountdown.Create(entityId: Props.entityId)
                                        : Element.Null,
                                    string.IsNullOrWhiteSpace(interactionLabel) ? Element.Null : SmallButton.Create(action: OnAction, label: interactionLabel, disabled: disabled)
                                })
                        }));

                if (Props.canExplorePermissions)
                {
                    return SimpleContextual.Create(
                        entries: new RishList<ContextualEntry>
                        {
                            new ContextualEntry
                            {
                                label = "See Permissions",
                                action = NavigateToPermissions
                            }
                        },
                        content: content);
                }

                return content;
            }

            private void OnAction()
            {
                switch (Props.interaction)
                {
                    case InteractionType.Visit:
                        MainSceneController.EnterPlayerHousing(Props.entityId);
                        break;
                    case InteractionType.RequestVisit:
                        var permission = State.permission;
                        if (permission.HasValue)
                        {
                            if (permission.Value is Permission.PendingVisitor or Permission.OverrideNoAccess) return;
                            MainSceneController.EnterPlayerHousing(Props.entityId);
                        }
                        else
                        {
                            SpacetimeService.conn.Reducers.PlayerHousingRequestAccess(new PlayerHousingRequestAccessRequest { BuildingEntityId = Props.buildingEntityId, OwnerEntityId = Props.entityId });
                        }
                        break;
                    case InteractionType.Manage:
                        using (ManagedContext.New())
                        {
                            OnOverlay(EvictOverlay.Create(
                                buildingEntityId: Props.buildingEntityId,
                                entityId: Props.entityId,
                                username: State.username,
                                closeOverlay: CloseOverlay));
                        }
                        break;
                }
            }

            private void NavigateToPermissions() => OnNavigation(NavigationRoute.Permissions, Props.entityId);

            private void OnNavigation(NavigationRoute route, ulong entityId) => Props.onNavigation?.Invoke(route, entityId);

            private void OnOverlay(Element v) => Props.onOverlay?.Invoke(v);
            private void CloseOverlay() => OnOverlay(Element.Null);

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

            private void PlayerUsernameState_OnUpdate(Global.EventContext context, Global.PlayerUsernameState oldRow, Global.PlayerUsernameState newRow)
            {
                if (newRow.EntityId != Props.entityId) return;

                Setup(newRow);
            }

            private void PlayerHousingEvictPlayerTimer_OnInsert(EventContext context, PlayerHousingEvictPlayerTimer row)
            {
                if (row.PlayerEntityId != Props.entityId) return;

                Setup(row);
            }
            private void PlayerHousingEvictPlayerTimer_OnDelete(EventContext context, PlayerHousingEvictPlayerTimer row)
            {
                if (row.PlayerEntityId != Props.entityId) return;

                Setup((PlayerHousingEvictPlayerTimer)null);
            }
            private void PlayerHousingEvictPlayerTimer_OnUpdate(EventContext context, PlayerHousingEvictPlayerTimer oldRow, PlayerHousingEvictPlayerTimer newRow)
            {
                if (newRow.PlayerEntityId != Props.entityId) return;

                Setup(newRow);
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

            private void Setup(Global.PlayerUsernameState state)
            {
                if (state == null)
                {
                    AsyncSetup();
                    return;
                }

                SetUsername(state.Username);
            }

            private void Setup(PlayerHousingEvictPlayerTimer timer) => SetUnderEviction(timer != null && timer.ScheduledAt.SecondsLeft() > 0);

            private async void AsyncSetup()
            {
                var results = await SpacetimeService.global.Db.PlayerUsernameState.RemoteQuery($"WHERE entity_id = {Props.entityId}");
                if (results.Length > 0)
                {
                    Setup(results[0]);
                }
            }
        }

        [RishValueType]
        public struct TenantTileProps
        {
            public ulong buildingEntityId;
            public ulong entityId;
            public TenantTile.InteractionType interaction;

            public ulong empireEntityId;
            public RishList<ulong> claimEntityIds;

            public bool canExplorePermissions;

            [IgnoreComparison]
            public Action<Element> onOverlay;

            [IgnoreComparison]
            public Action<NavigationRoute, ulong> onNavigation;
        }

        [RishValueType]
        public struct TenantTileState
        {
            public RishString username;
            public bool underEviction;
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