using System;
using BitCraft.Spacetime;
using RishUI;
using EventContext = BitCraft.Global.EventContext;

namespace BitCraft.UI.Randy
{
    public partial class PlayerHousingModal
    {
        public partial class PermissionItem : RishElement<PermissionItemProps, PermissionItemState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                switch (Props.group)
                {
                    case PermissionGroup.Player:
                        Setup(Global.PlayerUsernameState.Get(Props.entityId));
                        break;
                    case PermissionGroup.Claim:
                        Setup(Global.ClaimState.Get(Props.entityId));
                        break;
                    case PermissionGroup.Empire:
                        Setup(Global.EmpireState.Get(Props.entityId));
                        break;
                    case PermissionGroup.Everyone:
                        SetName("Everyone");
                        break;
                }
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                var dropdownOptions = new RishList<DropdownOption>();
                foreach (var permission in PermissionExtensions.All)
                {
                    if (permission is Permission.PendingVisitor or Permission.Usage or Permission.Owner) continue;
                    if (Props.group == PermissionGroup.Everyone && permission == Permission.OverrideNoAccess) continue;

                    dropdownOptions.Add(new DropdownOption
                    {
                        index = (int)permission,
                        icon = permission.GetIcon(),
                        label = permission.GetName()
                    });
                }

                return Square.Create(
                    className: new ClassName { "themed", "tint-white--20", "px-3", "py-2" },
                    radius: 1,
                    children: HStack.Create(
                        className: "align-items-center",
                        gap: 2,
                        children: new Children
                        {
                            VStack.Create(
                                className: "flex-grow-1",
                                children: new Children
                                {
                                    State.name.IsEmpty ? Element.Null : H6.Create(text: State.name, skipI18N: true),
                                    IconLabel.Create(
                                        icon: Props.group.GetIcon(),
                                        label: Props.group.GetName(),
                                        iconSize: 1)
                                }),
                            Props.canEdit
                                ? new Children
                                {
                                    Dropdown.Create(
                                        className: "player-housing-permission-role-dropdown",
                                        index: (int)Props.permission,
                                        options: dropdownOptions,
                                        action: Update),
                                    SmallButton.Create(action: Delete, icon: BasicIcons.Cross)
                                }
                                : Element.Null
                        }));
            }

            private void Update(int index) => Update((Permission)index);
            private void Update(Permission permission) => Props.updateAction?.Invoke(Props.entityId, permission, Props.group);
            private void Delete() => Props.deleteAction?.Invoke(Props.entityId);

            private void Setup(Global.PlayerUsernameState state)
            {
                if (state == null)
                {
                    GetRemoteUsername();
                    return;
                }

                SetName(state.CensoredUsername);
            }
            private async void GetRemoteUsername()
            {
                var results = await SpacetimeService.global.Db.PlayerUsernameState.RemoteQuery($"WHERE entity_id = {Props.entityId}");
                if (results.Length > 0)
                {
                    Setup(results[0]);
                }
            }

            private void Setup(Global.ClaimState state)
            {
                if (state == null)
                {
                    GetRemoteClaimName();
                    return;
                }

                SetName(state.CensoredName);
            }
            private async void GetRemoteClaimName()
            {
                var results = await SpacetimeService.global.Db.ClaimState.RemoteQuery($"WHERE entity_id = {Props.entityId}");
                if (results.Length > 0)
                {
                    Setup(results[0]);
                }
            }

            private void Setup(Global.EmpireState state)
            {
                if (state == null)
                {
                    GetRemoteEmpireName();
                    return;
                }

                SetName(state.CensoredName);
            }
            private async void GetRemoteEmpireName()
            {
                var results = await SpacetimeService.global.Db.EmpireState.RemoteQuery($"WHERE entity_id = {Props.entityId}");
                if (results.Length > 0)
                {
                    Setup(results[0]);
                }
            }
        }

        [RishValueType]
        public struct PermissionItemProps
        {
            public PermissionGroup group;
            public Permission permission;
            public ulong entityId;
            public bool canEdit;

            [IgnoreComparison]
            public Action<ulong, Permission, PermissionGroup> updateAction;
            [IgnoreComparison]
            public Action<ulong> deleteAction;
        }

        [RishValueType]
        public struct PermissionItemState
        {
            public RishString name;
            public int dropdownIndex;
        }
    }
}