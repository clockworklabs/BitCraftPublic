using System;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    // TODO: Copy-paste of old Claim EvictRentalTenantConfirmationOverlay. We need to refactor RentalTerminal.
    public partial class EvictRentalTenantConfirmationOverlay : RishElement<EvictRentalTenantConfirmationViewProps>
    {
        protected override Element Render()
        {
            return Modal.Overlay.Create(
                className: Props.overlayClassName,
                border: RTLDetails.Balanced(),
                content: EvictRentalTenantConfirmationView.Create(props: Props));
        }
    }

    public partial class EvictRentalTenantConfirmationView : RishElement<EvictRentalTenantConfirmationViewProps>
    {
        protected override Element Render()
        {
            var rent = SpacetimeService.conn.Db.RentState.EntityId.Find(Props.rentEntityId);
            if (rent == null) return Element.Null;

            var claimDesc = ClaimState.Get(rent.ClaimEntityId);
            if (claimDesc == null) return Element.Null;

            var isListed = rent.Active;
            var renterEntityId = isListed && rent.WhiteList.Count > 0 ? rent.WhiteList[0] : 0;
            var renter = claimDesc.GetMemberEntry(renterEntityId);
            var renterName = renter != null ? renter.UserName : "";

            return VStack.Create(
                gap: 3,
                className: new ClassName()
                {
                    "align-items-center",
                    "text-center",
                    "claim-confirm-overlay-view",
                },
                children: new Children
                {
                    H4.Create(text: "Are you sure?"),
                    P.Create(text:$"Do you want to evict {{0}}|~{renterName}"),
                    H6.Create(text: "They will have 24 hours to vacate their items and buildings before they are cleared."),
                    HStack.Create(
                        gap: 2,
                        className:"w-100",
                        children: new Children
                        {
                            SmallButton.Create(
                                className:"flex-fill",
                                irreversible: true,
                                type: SmallButton.Type.Primary,
                                label: $"Evict",
                                action: () => Props.confirmEvictRentalTenantAction(Props.rentEntityId)),
                            SmallButton.Create(
                                className:"flex-fill",
                                type: SmallButton.Type.Secondary,
                                label: "Cancel",
                                action: Props.cancelEvictRentalTenantAction)
                        })
                });
        }
    }

    [RishValueType]
    public struct EvictRentalTenantConfirmationViewProps
    {
        public ClassName overlayClassName;

        public ulong rentEntityId;

        public Action<ulong> confirmEvictRentalTenantAction;
        public Action cancelEvictRentalTenantAction;
    }
}