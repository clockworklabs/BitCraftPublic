using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class ShopModal
    {
        public partial class SellerView : RishElement<ShopSellerViewProps, ShopSellerViewState>
        {
            public enum Tabs
            {
                Listings,
                Stock,
                Logs,
                Count
            }

            protected override Element Render()
            {
                //todo: in the future, rent

                switch (State.contextCode)
                {
                    case ShopSellerViewContextCode.Editing:
                    case ShopSellerViewContextCode.AddNewListing:
                        {
                            return Props.marketModeEnabled
                                ? AddEditMarketModeListingView.Create(
                                    shopEntityId: Props.shopEntityId,
                                    buyTradeOrderEntityId: State.buyTradeOrderEntityId,
                                    sellTradeOrderEntityId: State.sellTradeOrderEntityId,
                                    returnAction: () => SetContextCode(ShopSellerViewContextCode.Listings))
                                : AddEditListingView.Create(
                                    context: State.contextCode,
                                    shopEntityId: Props.shopEntityId,
                                    orderEntityId: State.sellTradeOrderEntityId,
                                    returnAction: () => SetContextCode(ShopSellerViewContextCode.Listings),
                                    deleteListingConfirmAction: () =>
                                    {
                                        RequestManager.Shared.DeleteTradeOrder(State.sellTradeOrderEntityId, Props.shopEntityId);
                                        SetContextCode(ShopSellerViewContextCode.Listings);
                                    });
                        }
                    default:
                    case ShopSellerViewContextCode.Listings:
                        {
                            //add tabs
                            var tabs = new RishList<SmallTab>();
                            for (int i = 0, n = (int)Tabs.Count; i < n; i++)
                            {
                                var tab = (Tabs)i;
                                if (tab == Tabs.Logs && SpacetimeService.conn.Db.DeployableStateV2.EntityId.Find(Props.shopEntityId) != null)
                                {
                                    continue; //Hide logs tab for player deployables
                                }
                                tabs.Add(new SmallTab
                                {
                                    title = GetTabName(i),
                                    content = tab switch
                                    {
                                        Tabs.Listings => Listings.Create(
                                            isOwner: true,
                                            shopEntityId: Props.shopEntityId,
                                            marketModeEnabled: Props.marketModeEnabled,
                                            onListingClick: EditListing,
                                            onMarketModeListingClick: EditMarketModeListing,
                                            onAddNewListing: AddNewListing,
                                            overlayChangedAction: OnOverlay),
                                        Tabs.Stock => ShopStockView.Create(shopEntityId: Props.shopEntityId, onOverlay: OnOverlay),
                                        Tabs.Logs => StorageModal.StorageLogList.Create(entityId: Props.shopEntityId),
                                        _ => throw new ArgumentOutOfRangeException()
                                    }
                                });
                            }

                            return SmallTabsAutoNavigator.Create(
                                context: UIContext.Modal,
                                gap: 3,
                                tabs: tabs);
                        }
                }
            }

            private static string GetTabName(int index) => GetTabName((Tabs)index);
            private static string GetTabName(Tabs constructionTab) => constructionTab switch
            {
                Tabs.Listings => "Listings",
                Tabs.Stock => "Stock",
                Tabs.Logs => "Logs",
                _ => throw new ArgumentOutOfRangeException(nameof(constructionTab), constructionTab, null)
            };

            private void EditListing(ulong orderId)
            {
                SetSellTradeOrderEntityId(orderId);
                SetContextCode(ShopSellerViewContextCode.Editing);
            }

            private void EditMarketModeListing(ulong buyTradeOrderEntityId, ulong sellTradeOrderEntityId)
            {
                SetBuyTradeOrderEntityId(buyTradeOrderEntityId);
                SetSellTradeOrderEntityId(sellTradeOrderEntityId);
                SetContextCode(ShopSellerViewContextCode.Editing);
            }

            private void AddNewListing()
            {
                SetBuyTradeOrderEntityId(0);
                SetSellTradeOrderEntityId(0);
                SetContextCode(ShopSellerViewContextCode.AddNewListing);
            }

            private void OnOverlay(ModalOverlay v) => Props.onOverlay?.Invoke(v);
        }

        [RishValueType]
        public struct ShopSellerViewProps
        {
            public ulong shopEntityId;
            public bool marketModeEnabled;

            [IgnoreComparison]
            public Action<ModalOverlay> onOverlay;
        }

        [RishValueType]
        public struct ShopSellerViewState
        {
            public ShopSellerViewContextCode contextCode;
            public ulong buyTradeOrderEntityId;
            public ulong sellTradeOrderEntityId;
        }

        public enum ShopSellerViewContextCode
        {
            Listings = 0,
            Editing = 1,
            AddNewListing = 2
        }
    }
}