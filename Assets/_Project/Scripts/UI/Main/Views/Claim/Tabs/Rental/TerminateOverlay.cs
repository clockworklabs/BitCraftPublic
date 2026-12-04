using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class ClaimRentalsTab
    {
        public partial class TerminateOverlay : RishElement<TerminateOverlayProps>
        {
            protected override Element Render() => VStack.Create(
                gap: 3,
                className: new ClassName
                {
                    "claim-overlay",
                    "align-items-center",
                    "text-center"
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
                                label: "Terminate",
                                action: Confirm),
                            SmallButton.Create(
                                className:"flex-fill",
                                type: SmallButton.Type.Secondary,
                                label: "Cancel",
                                action: CloseOverlay)
                        })
                });

            private void Confirm()
            {
                RequestManager.Shared.RentTerminate(Props.entityId);
                CloseOverlay();
            }

            private void CloseOverlay() => Props.closeOverlayAction?.Invoke();
        }

        [RishValueType]
        public struct TerminateOverlayProps
        {
            public ulong entityId;

            [IgnoreComparison]
            public Action<ulong> confirmTerminateRentalAction;
            [IgnoreComparison]
            public Action closeOverlayAction;
        }
    }
}