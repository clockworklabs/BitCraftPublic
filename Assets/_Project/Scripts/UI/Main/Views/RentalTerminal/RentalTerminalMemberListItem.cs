using System;
using RishUI;


namespace BitCraft.UI.Randy
{
    public partial class RentalTerminalMemberListItem : RishElement<RentalTerminalMemberListItemProps>
    {
        protected override Element Render()
        {
            return HStack.Create(
                gap: 3,
                children: new Children
                {
                    //permissions list item
                    PlayerPermissions.Create(
                        entityId: Props.trustedGuestData.EntityId,
                        permissions: Props.trustedGuestData.Permissions),
                    Props.removeMemberAction == null ? Element.Null : SmallButton.Create(
                        icon: BasicIcons.Cross,
                        action: () => Props.removeMemberAction(Props.trustedGuestData))
                });
        }
    }

    [RishValueType]
    public struct RentalTerminalMemberListItemProps
    {
        public ClaimMemberPermissionsCode playerPermissions;
        public MemberData trustedGuestData;

        [IgnoreComparison] public Action<MemberData> removeMemberAction;
    }
}