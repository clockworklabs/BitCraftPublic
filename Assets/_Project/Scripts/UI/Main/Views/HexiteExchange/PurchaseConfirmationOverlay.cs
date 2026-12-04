using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class HexiteExchange
    {
        public partial class PurchaseConfirmationOverlay : RishElement<PurchaseConfirmationOverlayProps>
        {
            protected override Element Render() => VStack.Create(
                className: "hexite-exchange-confirm-overlay",
                gap: 3,
                children: new Children
                {
                    H4.Create(
                        className: "align-self-center",
                        text: "Confirm Purchase"),
                    Roots.Image.Create(
                        className: new ClassName
                        {
                            "hexite-exchange-confirm-overlay-image",
                            "align-self-center"
                        },
                        spriteAddress: Props.listing.spriteAddress),
                    H6.Create(
                        className: "align-self-center",
                        text: Props.listing.name),
                    HStack.Create(
                        className: new ClassName
                        {
                            "align-self-center",
                            "align-items-center",
                            "text-gold"
                        },
                        gap: 2,
                        children: new Children
                        {
                            Icon.Create(
                                size: 4,
                                symbol: BasicIcons.HexiteShard),
                            H2.Create(text: Props.listing.price.ToString("N0"))
                        }),
                    Props.additionalContent,
                    HStack.Create(
                        gap: 2,
                        children: new Children
                        {
                            SmallButton.Create(
                                className: "flex-basis-50",
                                label: "Confirm",
                                disabled: Props.isConfirmDisabled,
                                action: OnConfirmButtonClicked),
                            SmallButton.Create(
                                className: "flex-basis-50",
                                type: SmallButton.Type.Secondary,
                                label: "Cancel",
                                action: OnCancelButtonClicked)
                        }),
                });

            private void OnConfirmButtonClicked() => Props.confirmAction?.Invoke();

            private void OnCancelButtonClicked() => Props.cancelAction?.Invoke();
        }

        [RishValueType]
        public struct PurchaseConfirmationOverlayProps
        {
            public HexiteExchange.ListingInfo listing;
            public Element additionalContent;
            public bool isConfirmDisabled;

            public Action confirmAction;
            public Action cancelAction;
        }
    }
}