using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class HexiteExchange
    {
        public partial class PremiumItemConfirmationOverlay : RishElement<PremiumItemConfirmationOverlayProps>
        {
            protected override Element Render() => PurchaseConfirmationOverlay.Create(
                listing: Props.listing,
                additionalContent: P.Create(
                    className: new ClassName
                    {
                        "text-yellow",
                        "text-center"
                    },
                    text: "<b>Shards will be deducted and the item will be granted to your hub-account</b>",
                    enableRichText: true),
                confirmAction: OnConfirmButtonClicked,
                cancelAction: OnCancelButtonClicked
            );

            private void OnConfirmButtonClicked()
            {
                SpacetimeService.global.Reducers.PurchasePremiumItem(Props.listing.id);
                Props.confirmAction?.Invoke();
            }

            private void OnCancelButtonClicked() => Props.cancelAction?.Invoke();
        }

        [RishValueType]
        public struct PremiumItemConfirmationOverlayProps
        {
            public HexiteExchange.ListingInfo listing;

            public Action confirmAction;
            public Action cancelAction;
        }
    }
}