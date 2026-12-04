using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class MarketplaceModal
    {
        public enum HighlightType { Total, Price, Order }

        public struct OrdersHighlightData
        {
            public int amount;
            public int price;
            public HighlightType type;

            public static OrdersHighlightData Total(int amount) => new() { amount = amount, type = HighlightType.Total };

            public static OrdersHighlightData Price(int amount) => new() { amount = amount, type = HighlightType.Price };

            public static OrdersHighlightData Order(int quantity, int price) => new() { amount = quantity, price = price, type = HighlightType.Order };
        }

        public partial class OrdersTable : RishElement<OrdersTableProps, OrdersTableState>, IPropsListener<OrdersTableProps>
        {
            void IPropsListener<OrdersTableProps>.PropsDidChange(OrdersTableProps? prev)
            {
                if (Props.orders.IsValid) return;

                switch (Props.ordersType)
                {
                    case OrderType.Buy:
                        SpacetimeService.conn.Db.BuyOrderState.OnInsert += OnOrderInsert;
                        SpacetimeService.conn.Db.BuyOrderState.OnDelete += OnOrderDelete;
                        SpacetimeService.conn.Db.BuyOrderState.OnUpdate += OnOrderUpdate;
                        break;
                    case OrderType.Sell:
                        SpacetimeService.conn.Db.SellOrderState.OnInsert += OnOrderInsert;
                        SpacetimeService.conn.Db.SellOrderState.OnDelete += OnOrderDelete;
                        SpacetimeService.conn.Db.SellOrderState.OnUpdate += OnOrderUpdate;
                        break;
                }

                if (prev.HasValue)
                {
                    var prevValue = prev.Value;
                    if (prevValue.ordersType == Props.ordersType && prevValue.claimEntityId == Props.claimEntityId && prevValue.itemId == Props.itemId && prevValue.itemType == Props.itemType) return;
                }

                SetupOrders(Props.ordersType switch
                {
                    OrderType.Buy => SpacetimeService.conn.Db.BuyOrderState.Item.Filter((Props.itemId, (int)Props.itemType)),
                    OrderType.Sell => SpacetimeService.conn.Db.SellOrderState.Item.Filter((Props.itemId, (int)Props.itemType))
                });
            }

            void IPropsListener<OrdersTableProps>.PropsWillChange()
            {
                if (Props.orders.IsValid) return;

                switch (Props.ordersType)
                {
                    case OrderType.Buy:
                        SpacetimeService.conn.Db.BuyOrderState.OnInsert -= OnOrderInsert;
                        SpacetimeService.conn.Db.BuyOrderState.OnDelete -= OnOrderDelete;
                        SpacetimeService.conn.Db.BuyOrderState.OnUpdate -= OnOrderUpdate;
                        break;
                    case OrderType.Sell:
                        SpacetimeService.conn.Db.SellOrderState.OnInsert -= OnOrderInsert;
                        SpacetimeService.conn.Db.SellOrderState.OnDelete -= OnOrderDelete;
                        SpacetimeService.conn.Db.SellOrderState.OnUpdate -= OnOrderUpdate;
                        break;
                }
            }

            protected override Element Render()
            {
                var orders = Props.orders.IsValid ? Props.orders : State.orders;
                var children = new Children();
                var remaining = Props.highlight.amount;
                for (int i = 0, n = orders.Count; i < n; i++)
                {
                    var order = orders[i];
                    int highlight;
                    if (remaining > 0)
                    {
                        switch (Props.highlight.type)
                        {
                            case HighlightType.Total:
                                highlight = Mathf.Min(remaining, order.total);
                                remaining -= highlight;
                                break;
                            case HighlightType.Price:
                                highlight = remaining == order.unitPrice ? order.total : 0;
                                break;
                            case HighlightType.Order:
                                var priceMatches = Props.ordersType switch
                                {
                                    OrderType.Sell => order.unitPrice <= Props.highlight.price,
                                    OrderType.Buy => order.unitPrice >= Props.highlight.price
                                };
                                highlight = priceMatches ? Mathf.Min(remaining, order.total) : 0;
                                remaining -= highlight;
                                break;
                            default:
                                throw new ArgumentOutOfRangeException();
                        }
                    }
                    else
                    {
                        highlight = 0;
                    }

                    children.Add(OrderItem.Create(key: (ulong)order.unitPrice, order: order, highlight: highlight));
                }

                return SimpleContainer.Create(
                    className: "flex-basis-50",
                    content: VStack.Create(
                        className: new ClassName { "flex-grow-1", "p-3" },
                        gap: 3,
                        children: new Children
                        {
                            HStack.Create(
                                className: new ClassName { "py-2", "align-items-center" },
                                gap: 2,
                                children: new Children
                                {
                                    FlexibleRTL.Create(className: new ClassName { "flex-grow-1", "tint-wine--10" }),
                                    H5.Create(
                                        text: Props.ordersType switch
                                        {
                                            OrderType.Buy => "Current Buyers",
                                            OrderType.Sell => "Current Sellers"
                                        }),
                                    FlexibleRTL.Create(className: new ClassName { "flex-grow-1", "tint-wine--10" })
                                }),
                            HStack.Create(
                                className: new ClassName { "px-3", "justify-content-between" },
                                children: new Children
                                {
                                    P.Create(text: "Price"), P.Create(className: "text-gold", text: "Amount")
                                }),
                            children.IsValid
                                ? VScrollView.Create(
                                    className: "flex-grow-1",
                                    gap: 1,
                                    children: children)
                                : Empty.Create(
                                    className: "flex-grow-1",
                                    text: Props.ordersType switch
                                    {
                                        OrderType.Buy => "No buy orders exist",
                                        OrderType.Sell => "No sell orders exist"
                                    })
                        }));
            }

            private void OnOrderInsert(EventContext ctx, AuctionListingState newValue)
            {
                if (newValue.ItemType != (int)Props.itemType || newValue.ItemId != Props.itemId) return;

                AddOrder(newValue);
            }

            private void OnOrderDelete(EventContext ctx, AuctionListingState oldValue)
            {
                if (oldValue.ItemType != (int)Props.itemType || oldValue.ItemId != Props.itemId) return;

                RemoveOrder(oldValue);
            }

            private void OnOrderUpdate(EventContext ctx, AuctionListingState oldValue, AuctionListingState newValue)
            {
                if (newValue.ItemType == oldValue.ItemType && newValue.ItemId == oldValue.ItemId)
                {
                    if (newValue.ItemType == (int)Props.itemType && newValue.ItemId == Props.itemId && (newValue.Quantity != oldValue.Quantity || newValue.PriceThreshold != oldValue.PriceThreshold))
                    {
                        RemoveOrder(oldValue);
                        AddOrder(newValue);
                    }
                }
                else
                {
                    if (newValue.ItemType == (int)Props.itemType && newValue.ItemId == Props.itemId)
                    {
                        AddOrder(newValue);
                    }
                    else if (oldValue.ItemType == (int)Props.itemType && oldValue.ItemId == Props.itemId)
                    {
                        RemoveOrder(oldValue);
                    }
                }
            }

            private void SetupOrders(IEnumerable<AuctionListingState> orders)
            {
                SetOrders(RishList<Order>.Null);
                foreach (var order in orders)
                {
                    AddOrder(order);
                }
            }

            private void AddOrder(AuctionListingState state)
            {
                var newOrder = new Order { unitPrice = state.PriceThreshold, total = state.Quantity };

                using (ManagedContext.New())
                {
                    var added = false;
                    var orders = new RishList<Order>();
                    foreach (var order in State.orders)
                    {
                        if (!added)
                        {
                            var shouldAdd = Props.ordersType switch
                            {
                                OrderType.Buy => order.unitPrice < newOrder.unitPrice,
                                OrderType.Sell => order.unitPrice > newOrder.unitPrice
                            };
                            if (shouldAdd)
                            {
                                orders.Add(newOrder);
                                added = true;
                            }
                        }

                        if (!added && order.unitPrice == newOrder.unitPrice)
                        {
                            orders.Add(order + newOrder);
                            added = true;
                        }
                        else
                        {
                            orders.Add(order);
                        }
                    }

                    if (!added)
                    {
                        orders.Add(newOrder);
                    }

                    SetOrders(orders);
                }
            }

            private void RemoveOrder(AuctionListingState state)
            {
                var oldOrder = new Order { unitPrice = state.PriceThreshold, total = state.Quantity };

                using (ManagedContext.New())
                {
                    var orders = new RishList<Order>();
                    foreach (var order in State.orders)
                    {
                        Order newOrder;
                        if (order.unitPrice == state.PriceThreshold)
                        {
                            if (order.total <= oldOrder.total) continue;
                            newOrder = order - oldOrder;
                        }
                        else
                        {
                            newOrder = order;
                        }

                        orders.Add(newOrder);
                    }

                    SetOrders(orders);
                }
            }
        }

        [RishValueType]
        public struct OrdersData
        {
            public RishList<Order> orders;
            public OrdersHighlightData highlight;
        }

        [RishValueType]
        public struct OrdersTableProps
        {
            public OrderType ordersType;
            public ulong claimEntityId;
            public int itemId;
            public ItemType itemType;
            public OrdersData data;

            public RishList<Order> orders => data.orders;
            public OrdersHighlightData highlight => data.highlight;
        }

        [RishValueType]
        public struct OrdersTableState
        {
            public RishList<Order> orders;
        }
    }
}