using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class MarketplaceOrdersTab
    {
        public partial class ClosedOrders : RishElement<ClosedOrdersProps>
        {
            protected override Element Render()
            {
                var hexcoins = 0;
                var buyOrders = new Children();
                var claimableBuyOrders = 0;
                foreach (var order in Props.orders)
                {
                    if (order.claimEntityId == Props.claimEntityId && order is { itemType: ItemType.Item, itemId: 1 })
                    {
                        hexcoins += order.quantity;
                    }
                    else
                    {
                        if (order.claimEntityId == Props.claimEntityId) claimableBuyOrders++;
                        buyOrders.Add(ClosedListing.Create(
                            claimEntityId: Props.claimEntityId,
                            originClaimEntityId: order.claimEntityId,
                            itemType: order.itemType,
                            itemId: order.itemId,
                            buildingEntityId: Props.buildingEntityId,
                            entityId: order.orders));
                    }
                }

                return VStack.Create(
                gap: 1,
                children: new Children
                {
                    HStack.Create(
                        className: new ClassName
                        {
                            "marketplace-orders-header",
                            "align-items-center"
                        },
                        gap: 3,
                        children: new Children
                        {
                            H4.Create(text: "Collect"),
                            FlexibleRTL.Create(className: "flex-grow-1"),
                            Props.orders.Count > 0
                                ? HStack.Create(
                                    className: "align-items-center",
                                    gap: 1,
                                    children: new Children
                                    {
                                        hexcoins > 0
                                            ? Square.Create(
                                                className: new ClassName
                                                {
                                                    "p-1",
                                                    "tint-sand--20"
                                                },
                                                radius: 1,
                                                children: new Children
                                                {
                                                    Square.Create(
                                                        className: new ClassName
                                                        {
                                                            "absolute-fill",
                                                            "tint-sand--50"
                                                        },
                                                        radius: 1,
                                                        outline: true),
                                                    HStack.Create(
                                                        className: "align-items-center",
                                                        gap: 2,
                                                        children: new Children
                                                        {
                                                            HexcoinLabel.Create(value: hexcoins, labelHierarchy: HexcoinLabel.LabelHierarchy.H6),
                                                            SmallButton.Create(action: ClaimSellOrders, label: "Claim Hexcoins")
                                                        })
                                                })
                                            : Element.Null,
                                        claimableBuyOrders > 0
                                            ? Square.Create(
                                                className: new ClassName
                                                {
                                                    "p-1",
                                                    "tint-sand--20"
                                                },
                                                radius: 1,
                                                children: new Children
                                                {
                                                    Square.Create(
                                                        className: new ClassName
                                                        {
                                                            "absolute-fill",
                                                            "tint-sand--50"
                                                        },
                                                        radius: 1,
                                                        outline: true),
                                                    HStack.Create(
                                                        className: "align-items-center",
                                                        gap: 2,
                                                        children: new Children
                                                        {
                                                            H6.Create(className: "px-2", text: $"{{0}} Claimable Orders|~{claimableBuyOrders}"),
                                                            SmallButton.Create(action: ClaimBuyOrders, label: "Collect Orders")
                                                        })
                                                })
                                            : Element.Null
                                    })
                                : Element.Null
                        }),
                    buyOrders.Count > 0
                        ? MarketplaceModal.ListingsTable.Create(
                            tab: MarketplaceModal.Tabs.Orders,
                            interaction: MarketplaceModal.Listing.InteractionType.Claim,
                            children: buyOrders)
                        : Empty.Create(text: "No orders to collect")
                });
            }

            private void ClaimSellOrders()
            {
                foreach (var order in Props.orders)
                {
                    if (order.claimEntityId != Props.claimEntityId) continue;
                    if (order.itemType != ItemType.Item || order.itemId != 1) continue;
                    foreach (var entityId in order.orders)
                    {
                        SpacetimeService.conn.Reducers.OrderCollect(
                            new PlayerOrderCollectRequest
                            {
                                BuildingEntityId = Props.buildingEntityId, // Why do we need this?
                                ClosedListingEntityId = entityId
                            });
                    }
                }
            }

            private void ClaimBuyOrders()
            {
                foreach (var order in Props.orders)
                {
                    if (order.claimEntityId != Props.claimEntityId) continue;
                    if (order.itemType == ItemType.Item && order.itemId == 1) continue;
                    foreach (var entityId in order.orders)
                    {
                        SpacetimeService.conn.Reducers.OrderCollect(
                            new PlayerOrderCollectRequest
                            {
                                BuildingEntityId = Props.buildingEntityId, // Why do we need this?
                                ClosedListingEntityId = entityId
                            });
                    }
                }
            }
        }

        [RishValueType]
        public struct ClosedOrdersProps
        {
            public ulong buildingEntityId;
            public ulong claimEntityId;
            public RishList<MarketplaceClosedOrder> orders;
        }
    }
}
