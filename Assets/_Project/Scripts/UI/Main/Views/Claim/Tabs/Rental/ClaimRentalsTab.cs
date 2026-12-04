using System;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class ClaimRentalsTab : RishElement<ClaimRentalsTabProps>
    {
        protected override Element Render() => VStack.Create(
            className: "claim-active-tab",
            gap: 4,
            children: Div.Create(
                className: new ClassName
                {
                    "claim-scroll-container",
                    "h-100",
                },
                children: VScrollView.Create(
                    className: "flex-grow-1",
                    gap: 2,
                    children: new Children
                    {
                        Props.localPlayerPermissions >= ClaimMemberPermissionsCode.CoOwner
                            ? PurchaseSupplies.Create(
                                claimEntityId: Props.claimEntityId)
                            : Element.Null,
                        Props.localPlayerPermissions >= ClaimMemberPermissionsCode.CoOwner
                            ? Treasury.Create(
                                claimEntityId: Props.claimEntityId,
                                onOverlay: SappyProps.OnOverlay)
                            : Element.Null,
                        //Uncomment when we re-enable rentals
                        // Props.localPlayerPermissions < ClaimMemberPermissionsCode.Member
                        //     ? ComplexContainer.Create(
                        //         borderDetails: RTLDetails.Simple(),
                        //         content: HStack.Create(
                        //             className: "p-4",
                        //             gap: 4,
                        //             children: new Children
                        //             {
                        //                 H6.Create(
                        //                     className: new ClassName
                        //                     {
                        //                         "flex-grow-1",
                        //                         "text-middle-left",
                        //                     },
                        //                     text: "You must be a claim member to rent."),
                        //                 SmallButton.Create(
                        //                     type: SmallButton.Type.Primary,
                        //                     label: "See Available Openings",
                        //                     action: NavigateToRecruitment)
                        //             }))
                        //     : VStack.Create(
                        //         gap: 2,
                        //         children: new Children
                        //         {
                        //             PlayerRentals.Create(
                        //                 claimEntityId: Props.claimEntityId,
                        //                 onOverlay: OnOverlay),
                        //             Openings.Create(
                        //                 claimEntityId: Props.claimEntityId,
                        //                 localPlayerPermissions: Props.localPlayerPermissions,
                        //                 onOverlay: OnOverlay)
                        //         })
                    })));

        // private void NavigateToRecruitment() => Props.navigateAction?.Invoke(ClaimModalView.Tabs.Recruit);
    }

    [RishValueType]
    public struct ClaimRentalsTabProps
    {
        public ulong claimEntityId;
        public ClaimMemberPermissionsCode localPlayerPermissions;

        [IgnoreComparison]
        public Action<ClaimModalView.Tabs> navigateAction;

        [IgnoreComparison]
        public Action<Element> onOverlay;
    }
}