using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class ClaimMembersTab
    {
        public partial class PermissionsToggles : RishElement<PermissionsTogglesProps>
        {
            protected override Element Render() => VStack.Create(
                gap: 2,
                children: new Children
                {
                    LabeledToggle.Create(
                        icon: BasicIcons.Armor,
                        label: "Officer",
                        toggleOn: Props.permissions.HasFlag(ClaimMemberPermissionsCode.Officer),
                        toggleAction: hasPerm => TogglePermission(ClaimMemberPermissionsCode.Officer, hasPerm)),
                    LabeledToggle.Create(
                        icon: BasicIcons.Store,
                        label: "Storage",
                        toggleOn: Props.permissions.HasFlag(ClaimMemberPermissionsCode.StorageAuthorization),
                        toggleAction: hasPerm => TogglePermission(ClaimMemberPermissionsCode.StorageAuthorization, hasPerm)),
                    LabeledToggle.Create(
                        icon: BasicIcons.Durability,
                        label: "Build",
                        toggleOn: Props.permissions.HasFlag(ClaimMemberPermissionsCode.BuildingAuthorization),
                        toggleAction: hasPerm => TogglePermission(ClaimMemberPermissionsCode.BuildingAuthorization, hasPerm))
                });

            private void TogglePermission(ClaimMemberPermissionsCode perm, bool hasPerm)
            {
                Props.togglePermissionAction.Invoke(perm, hasPerm);
            }
        }

        [RishValueType]
        public struct PermissionsTogglesProps
        {
            public ClaimMemberPermissionsCode permissions;

            [IgnoreComparison]
            public Action<ClaimMemberPermissionsCode, bool> togglePermissionAction;
        }
    }
}