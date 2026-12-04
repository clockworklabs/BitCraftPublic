using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    // TODO: Old copy and paste from Claim MemberPermissionOptions. We need to clean RentalTerminal.
    public partial class MemberPermissionOptions : RishElement<MemberPermissionOptionsProps>
    {
        protected override Element Render()
        {
            return VStack.Create(
                gap: 2,
                children: new Children
                {
                    LabeledToggle.Create(
                        icon: BasicIcons.Armor,
                        label: "Officer",
                        toggleOn: Props.memberData.Permissions.HasFlag(ClaimMemberPermissionsCode.Officer),
                        toggleAction: (hasPerm)=>TogglePermission(ClaimMemberPermissionsCode.Officer, hasPerm)),
                    LabeledToggle.Create(
                        icon: BasicIcons.Store,
                        label: "Storage",
                        toggleOn: Props.memberData.Permissions.HasFlag(ClaimMemberPermissionsCode.StorageAuthorization),
                        toggleAction: (hasPerm)=>TogglePermission(ClaimMemberPermissionsCode.StorageAuthorization, hasPerm)),
                    LabeledToggle.Create(
                        icon: BasicIcons.Durability,
                        label: "Build",
                        toggleOn: Props.memberData.Permissions.HasFlag(ClaimMemberPermissionsCode.BuildingAuthorization),
                        toggleAction: (hasPerm)=>TogglePermission(ClaimMemberPermissionsCode.BuildingAuthorization, hasPerm))
                });
        }

        private void TogglePermission(ClaimMemberPermissionsCode perm, bool hasPerm)
        {
            Props.togglePermissionAction.Invoke(perm, hasPerm);
        }
    }

    [RishValueType]
    public struct MemberPermissionOptionsProps
    {
        public MemberData memberData;

        [IgnoreComparison] public Action<ClaimMemberPermissionsCode, bool> togglePermissionAction;
    }

}