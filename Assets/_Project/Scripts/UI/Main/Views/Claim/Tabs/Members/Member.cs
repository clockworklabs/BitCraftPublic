using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class ClaimMembersTab
    {
        public partial class Member : RishElement<MemberProps>
        {
            protected override Element Render() => HStack.Create(
                className: "claim-member-item",
                gap: 3,
                children: new Children
                {
                    PlayerPermissions.Create(
                        entityId: Props.entityId,
                        permissions: Props.permissions),
                    SmallButton.Create(
                        action: Edit,
                        icon: BasicIcons.Pencil,
                        disabled: Props.localPlayerPermissions < ClaimMemberPermissionsCode.Officer || Props.permissions >= ClaimMemberPermissionsCode.Owner || (Props.permissions.HasFlag(ClaimMemberPermissionsCode.CoOwner) && !Props.localPlayerPermissions.HasFlag(ClaimMemberPermissionsCode.CoOwner)))
                });

            private void Edit() => Props.editMemberAction?.Invoke(Props.entityId);
        }

        [RishValueType]
        public struct MemberProps
        {
            public ulong entityId;
            public ClaimMemberPermissionsCode permissions;

            public ClaimMemberPermissionsCode localPlayerPermissions;

            [IgnoreComparison]
            public Action<ulong> editMemberAction;
        }
    }
}