using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    // TODO: Copy-paste of old Claim TerminateRentalConfirmationOverlay. We need to refactor RentalTerminal.
    public partial class TerminateRentalConfirmationOverlay : RishElement<TerminateRentalConfirmationViewProps>
    {
        protected override Element Render()
        {
            return Modal.Overlay.Create(
                className: Props.overlayClassName,
                border: RTLDetails.Balanced(),
                content: TerminateRentalConfirmationView.Create(props: Props));
        }
    }

    public partial class TerminateRentalConfirmationView : RishElement<TerminateRentalConfirmationViewProps>
    {
        protected override Element Render()
        {
            return VStack.Create(
                gap: 3,
                className: new ClassName()
                {
                    "align-items-center",
                    "text-center",
                    "rental-terminate-rent-view",
                },
                children: new Children
                {
                    H4.Create(text: "Are you sure?"),
                    P.Create(text:"Do you want to terminate your rental?"),
                    H6.Create(text: "By terminating your rental, your building and items will become property of the town. However you will get back all uncollected rental hex coins."),
                    HStack.Create(
                        gap: 2,
                        className:"w-100",
                        children: new Children
                        {
                            SmallButton.Create(
                                className:"flex-fill",
                                irreversible: true,
                                type: SmallButton.Type.Primary,
                                label: $"Terminate",
                                action: () => Props.confirmTerminateRentalAction(Props.rentEntityId)),
                            SmallButton.Create(
                                className:"flex-fill",
                                type: SmallButton.Type.Secondary,
                                label: "Cancel",
                                action: Props.cancelTerminateRentalAction)
                        })
                });
        }
    }

    [RishValueType]
    public struct TerminateRentalConfirmationViewProps
    {
        public ClassName overlayClassName;

        public ulong rentEntityId;

        [IgnoreComparison] public Action<ulong> confirmTerminateRentalAction;
        [IgnoreComparison] public Action cancelTerminateRentalAction;
    }
}