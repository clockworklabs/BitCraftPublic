using System;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class ClaimMembersTab : RishElement<ClaimMembersTabProps>
    {
        protected override Element Render() => VStack.Create(
            className: "claim-active-tab",
            gap: 2,
            children: new Children
            {
                HStack.Create(
                    gap: 3,
                    children: new Children
                    {
                        H5.Create(
                            className: new ClassName
                            {
                                "flex-grow-1",
                                "text-middle-left"
                            },
                            text: $"Members ({{0}}/{{1}})|~{Props.membersCount}|~{Props.membersMax}"),
                        Props.localPlayerPermissions >= ClaimMemberPermissionsCode.CoOwner
                            ? SmallButton.Create(action: OnAddMember, label: "Add a Member")
                            : Element.Null
                    }),
                Grid.Create(
                    claimEntityId: Props.claimEntityId,
                    localPlayerPermissions: Props.localPlayerPermissions,
                    savePermissionsAction: SavePermissions,
                    onOverlay: OnOverlay),
#if !BITCRAFT_PRODUCTION
                CheatModes.IsGameMaster ? HStack.Create(gap: 3, children: new Children {
                    SmallButton.Create(irreversible: true, action: () => SpacetimeService.conn.Reducers.CheatClaimTakeOwnership(Props.claimEntityId), label: "Cheat Take Ownership")
                }) : Element.Null,
#endif
            });

        private void OnAddMember()
        {
            using (ManagedContext.New())
            {
                OnOverlay(AddMemberOverlay.Create(
                    claimEntityId: Props.claimEntityId,
                    savePermissionsAction: SavePermissions,
                    cancelAction: CloseOverlay));
            }
        }

        private void SavePermissions(ulong entityId, ClaimMemberPermissionsCode permissions)
        {
            RequestManager.Shared.ClaimSetMemberPermissions(Props.claimEntityId, entityId,
                permissions.HasFlag(ClaimMemberPermissionsCode.StorageAuthorization),
                permissions.HasFlag(ClaimMemberPermissionsCode.BuildingAuthorization),
                permissions.HasFlag(ClaimMemberPermissionsCode.Officer),
                permissions.HasFlag(ClaimMemberPermissionsCode.CoOwner));

            CloseOverlay();
        }

        private void CloseOverlay() => OnOverlay(Element.Null);
    }

    [RishValueType]
    public struct ClaimMembersTabProps
    {
        public ulong claimEntityId;

        public ClaimMemberPermissionsCode localPlayerPermissions;
        public int membersCount;
        public int membersMax;

        [IgnoreComparison]
        public Action<Element> onOverlay;
    }
}