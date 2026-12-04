using System;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class ShopModal
    {
        public partial class BuyerView : RishElement<ShopBuyerViewProps>
        {
            protected override Element Render() => Listings.Create(
                isOwner: false,
                marketModeEnabled: Props.marketModeEnabled,
                onListingClick: OnTradeListing,
                shopEntityId: Props.shopEntityId,
                treasury: Props.treasury,
                isTravelerShop: Props.isTravelerShop);

            private void OnTradeListing(ulong orderId)
            {
                using (ManagedContext.New())
                {
                    OnOverlay(ShopTradeView.Create(
                        shopEntityId: Props.shopEntityId,
                        treasury: Props.treasury,
                        orderEntityId: orderId,
                        tradeAction: null,
                        returnAction: CloseOverlay));
                }
            }

            private void OnOverlay(ModalOverlay overlay) => Props.onOverlay?.Invoke(overlay);
            private void CloseOverlay() => OnOverlay(default);
        }

        [RishValueType]
        public struct ShopBuyerViewProps
        {
            public ulong shopEntityId;
            public uint treasury;
            public bool marketModeEnabled;
            public bool isTravelerShop;

            [IgnoreComparison]
            public Action<ModalOverlay> onOverlay;
        }
    }
}