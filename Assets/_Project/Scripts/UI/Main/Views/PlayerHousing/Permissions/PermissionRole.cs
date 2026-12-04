using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class PlayerHousingModal
    {
        public partial class PermissionRole : RishElement<PermissionRoleProps, PermissionRoleState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                if (Props.permission != Permission.Owner)
                {
                    SpacetimeService.conn.Db.PermissionState.OnInsert += PermissionState_OnInsert;
                    SpacetimeService.conn.Db.PermissionState.OnDelete += PermissionState_OnDelete;
                    SpacetimeService.conn.Db.PermissionState.OnUpdate += PermissionState_OnUpdate;
                }

                Setup();
            }
            void IPropsListener.PropsWillChange()
            {
                if (Props.permission != Permission.Owner)
                {
                    SpacetimeService.conn.Db.PermissionState.OnInsert -= PermissionState_OnInsert;
                    SpacetimeService.conn.Db.PermissionState.OnDelete -= PermissionState_OnDelete;
                    SpacetimeService.conn.Db.PermissionState.OnUpdate -= PermissionState_OnUpdate;
                }
            }

            protected override Element Render()
            {
                var icon = Props.permission.GetIcon();
                var name = Props.permission.GetName();
                string info;
                switch (Props.permission)
                {
                    // case Permission.PendingVisitor:
                    //     break;
                    case Permission.Visitor:
                        info = "Has the ability to visit the house.";
                        break;
                    // case Permission.Usage:
                    //     break;
                    case Permission.Inventory:
                        info = "Has the ability to withdraw and deposit inventory from the house, plus Visitor permissions.";
                        break;
                    case Permission.Build:
                        info = "Has the ability to place and work on construction in the house, plus Inventory and Visitor permissions.";
                        break;
                    case Permission.CoOwner:
                        info = "Manages all permissions except Owner and Co-Owner.\nHas Builder, Inventory, and Visitor permissions.";
                        break;
                    case Permission.OverrideNoAccess:
                        info = "Is blocked from visiting the house.";
                        break;
                    case Permission.Owner:
                        info = "Executes administrative actions.\nManages all permissions.\nHas Builder, Inventory, and Visitor permissions.";
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }

                var isOwner = Props.permission == Permission.Owner;

                return LargeExpandableView.Create(
                    icon: icon,
                    name: name,
                    infoTitle: name,
                    info: info,
                    metadata: isOwner ? State.children : Element.Null,
                    content: isOwner
                        ? Element.Null
                        : VStack.Create(
                            gap: 3,
                            children: new Children
                            {
                                VStack.Create(gap: 1, children: State.children),
                                Props.canEdit ? NewPermission.Create(permission: Props.permission, addPermission: SetPermission) : Element.Null
                            }));
            }

            private void SetPermission(ulong entityId, Permission permission, PermissionGroup group)
            {
                if (!Props.canEdit) return;
                SpacetimeService.conn.Reducers.PermissionEdit(new PlayerPermissionEditRequest
                {
                    AllowedEntityId = entityId,
                    OrdainedEntityId = Props.entityId,
                    Permission = permission,
                    Group = group
                });
            }
            private void DeletePermission(ulong entityId)
            {
                if (!Props.canEdit) return;
                SpacetimeService.conn.Reducers.PermissionEdit(new PlayerPermissionEditRequest
                {
                    OrdainedEntityId = Props.entityId,
                    AllowedEntityId = entityId
                });
            }

            private void Setup()
            {
                if (Props.permission != Permission.Owner)
                {
                    foreach (var row in SpacetimeService.conn.Db.PermissionState.OrdainedEntityId.Filter(Props.entityId))
                    {
                        if (row.OrdainedEntityId != Props.entityId || row.Rank != (int)Props.permission) continue;
                        Add(row, true);
                    }
                }

                SetupChildren();
            }

            private void PermissionState_OnInsert(EventContext context, PermissionState row)
            {
                if (row.OrdainedEntityId != Props.entityId || row.Rank != (int)Props.permission) return;

                Add(row);
            }
            private void PermissionState_OnDelete(EventContext context, PermissionState row)
            {
                if (row.OrdainedEntityId != Props.entityId || row.Rank != (int)Props.permission) return;

                Remove(row);
            }
            private void PermissionState_OnUpdate(EventContext context, PermissionState oldRow, PermissionState newRow)
            {
                if (newRow.OrdainedEntityId != Props.entityId || oldRow.Rank == newRow.Rank) return;

                if (oldRow.Rank == (int)Props.permission)
                {
                    Remove(oldRow);
                }
                else if (newRow.Rank == (int)Props.permission)
                {
                    Add(newRow);
                }
            }

            private void Add(PermissionState state, bool initialSetup = false) => Add(new Data { group = (PermissionGroup)state.Group, entityId = state.AllowedEntityId }, initialSetup);
            private void Add(Data data, bool initialSetup)
            {
                using (ManagedContext.New())
                {
                    var dirty = false;
                    var result = new RishList<Data>();
                    foreach (var current in State.list)
                    {
                        if (current.group == data.group && current.entityId == data.entityId) return;
                        if (!dirty && data.group < current.group)
                        {
                            dirty = true;
                            result.Add(data);
                        }

                        result.Add(current);
                    }

                    if (!dirty)
                    {
                        result.Add(data);
                    }

                    SetList(result);
                }

                if (initialSetup) return;

                SetupChildren();
            }

            private void Remove(PermissionState state) => Remove(new Data { group = (PermissionGroup)state.Group, entityId = state.AllowedEntityId });
            private void Remove(Data data)
            {
                using (ManagedContext.New())
                {
                    var dirty = false;
                    var result = new RishList<Data>();
                    foreach (var current in State.list)
                    {
                        if (current.group == data.group && current.entityId == data.entityId)
                        {
                            dirty = true;
                            continue;
                        }

                        result.Add(current);
                    }

                    if (!dirty) return;

                    SetList(result);
                }

                SetupChildren();
            }

            private void SetupChildren()
            {
                using (ManagedContext.New())
                {
                    Children children;
                    if (Props.permission == Permission.Owner)
                    {
                        children = OwnerUsername.Create(entityId: Props.entityId);
                    }
                    else
                    {
                        children = new Children();
                        foreach (var data in State.list)
                        {
                            children.Add(PermissionItem.Create(
                                key: data.entityId,
                                group: data.group,
                                entityId: data.entityId,
                                permission: Props.permission,
                                canEdit: Props.canEdit,
                                updateAction: SetPermission,
                                deleteAction: DeletePermission));
                        }
                    }

                    SetChildren(children);
                }
            }

            public struct Data
            {
                public PermissionGroup group;
                public ulong entityId;
            }
        }

        [RishValueType]
        public struct PermissionRoleProps
        {
            public ulong entityId;
            public Permission permission;
            public bool canEdit;
        }

        [RishValueType]
        public struct PermissionRoleState
        {
            public RishList<PermissionRole.Data> list;
            public Children children;
        }
    }
}