using System;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class PlayerHousingModal
    {
        public partial class NewPermission : RishElement<NewPermissionProps, NewPermissionState>
        {
            protected override Element Render()
            {
                var dropdownOptions = new RishList<DropdownOption>();
                foreach (var permissionGroup in PermissionGroupExtensions.All)
                {
                    if (permissionGroup == PermissionGroup.Everyone && Props.permission == Permission.OverrideNoAccess) continue;
                    if (permissionGroup is PermissionGroup.Claim or PermissionGroup.Empire) continue; // TODO: Super temporary until we fix duplicated names for claims and permission errors with empires

                    dropdownOptions.Add(new DropdownOption
                    {
                        index = (int)permissionGroup,
                        icon = permissionGroup.GetIcon(),
                        label = permissionGroup.GetName()
                    });
                }

                return HStack.Create(
                    className: new ClassName
                    {
                        "align-items-center",
                        "justify-content-between"
                    },
                    gap: 1,
                    children: new Children
                    {
                        Dropdown.Create(
                            className: "player-housing-permission-group-dropdown",
                            index: (int)State.group,
                            action: SetGroup,
                            options: dropdownOptions),
                        State.group == PermissionGroup.Everyone
                            ? SmallButton.Create(className: "mx-2", action: AddPermission, label: "New")
                            : SubmitTextInput.Create(
                                className: "flex-grow-1",
                                value: State.name,
                                invalid: State.notFound,
                                onChange: SetName,
                                displayValue: "Name",
                                displayValueIsPlaceholder: true,
                                buttonLabel: "New",
                                submitAction: AddPermission,
                                buttonDisabled: State.name.IsEmpty)
                    });
            }

            private async void AddPermission()
            {
                ulong entityId;
                switch (State.group)
                {
                    case PermissionGroup.Player:
                        var usernameResults = await SpacetimeService.global.Db.PlayerLowercaseUsernameState.RemoteQuery($"WHERE username_lowercase = '{State.name.ToLowerInvariant()}'");
                        if (usernameResults.Length <= 0)
                        {
                            UIState.ShowBannerNotification("Player not found.", NotificationSeverity.ActionDenied);
                            SetNotFound(true);
                            return;
                        }
                        entityId = usernameResults[0].EntityId;
                        break;
                    case PermissionGroup.Claim:
                        var claimResults = await SpacetimeService.global.Db.ClaimState.RemoteQuery($"WHERE name = '{State.name}'");
                        if (claimResults.Length <= 0)
                        {
                            UIState.ShowBannerNotification("Claim not found. The search is case sensitive.", NotificationSeverity.ActionDenied);
                            SetNotFound(true);
                            return;
                        }
                        entityId = claimResults[0].EntityId;
                        break;
                    case PermissionGroup.Empire:
                        var empireResult = Global.EmpireState.GetByName(State.name);
                        if (empireResult == null)
                        {
                            UIState.ShowBannerNotification("Empire not found.", NotificationSeverity.ActionDenied);
                            SetNotFound(true);
                            return;
                        }
                        entityId = empireResult.EntityId;
                        break;
                    case PermissionGroup.Everyone:
                        entityId = 0;
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }

                Props.addPermission?.Invoke(entityId, Props.permission, State.group);

                ResetState();
            }

            private void SetGroup(int index) => SetGroup((PermissionGroup)index);
            private void SetGroup(PermissionGroup group)
            {
                RishSetGroup(group);
                SetNotFound(false);
            }

            private void SetName(string name) => SetName((RishString)name);
            private void SetName(RishString name)
            {
                RishSetName(name);
                SetNotFound(false);
            }
        }

        [RishValueType]
        public struct NewPermissionProps
        {
            public Permission permission;

            [IgnoreComparison]
            public Action<ulong, Permission, PermissionGroup> addPermission;
        }

        [RishValueType]
        public struct NewPermissionState
        {
            public PermissionGroup group;
            public RishString name;
            public bool notFound;
        }
    }
}