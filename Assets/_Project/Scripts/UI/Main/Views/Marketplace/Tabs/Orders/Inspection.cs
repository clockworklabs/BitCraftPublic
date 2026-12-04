using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class MarketplaceOrdersTab
    {
        public partial class Inspection : RishElement<InspectionProps, InspectionState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                switch (Props.orderType)
                {
                    case MarketplaceModal.OrderType.Buy:
                        Setup(SpacetimeService.conn.Db.BuyOrderState.EntityId.Find(Props.entityId));
                        SpacetimeService.conn.Db.BuyOrderState.OnInsert += OnOrderInsert;
                        SpacetimeService.conn.Db.BuyOrderState.OnDelete += OnOrderDelete;
                        SpacetimeService.conn.Db.BuyOrderState.OnUpdate += OnOrderUpdate;
                        SetupOtherOrders(SpacetimeService.conn.Db.BuyOrderState.Item.Filter((State.itemId, (int)State.itemType)));
                        break;
                    case MarketplaceModal.OrderType.Sell:
                        Setup(SpacetimeService.conn.Db.SellOrderState.EntityId.Find(Props.entityId));
                        SpacetimeService.conn.Db.SellOrderState.OnInsert += OnOrderInsert;
                        SpacetimeService.conn.Db.SellOrderState.OnDelete += OnOrderDelete;
                        SpacetimeService.conn.Db.SellOrderState.OnUpdate += OnOrderUpdate;
                        SetupOtherOrders(SpacetimeService.conn.Db.SellOrderState.Item.Filter((State.itemId, (int)State.itemType)));
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
                SetupInventoryCount(InventoryState.GetByOwner(Player.LocalEntityId, Props.inventoryIndex));

                SetUnitPrice(State.orderUnitPrice);
                SetQuantity(State.orderQuantity);
            }
            void IPropsListener.PropsWillChange()
            {
                switch (Props.orderType)
                {
                    case MarketplaceModal.OrderType.Buy:
                        SpacetimeService.conn.Db.BuyOrderState.OnInsert -= OnOrderInsert;
                        SpacetimeService.conn.Db.BuyOrderState.OnDelete -= OnOrderDelete;
                        SpacetimeService.conn.Db.BuyOrderState.OnUpdate -= OnOrderUpdate;
                        break;
                    case MarketplaceModal.OrderType.Sell:
                        SpacetimeService.conn.Db.SellOrderState.OnInsert -= OnOrderInsert;
                        SpacetimeService.conn.Db.SellOrderState.OnDelete -= OnOrderDelete;
                        SpacetimeService.conn.Db.SellOrderState.OnUpdate -= OnOrderUpdate;
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }

            protected override Element Render()
            {
                var maxCoins = Props.orderType switch
                {
                    MarketplaceModal.OrderType.Buy => State.inventoryCount + State.orderUnitPrice * State.orderQuantity,
                    MarketplaceModal.OrderType.Sell => MarketplaceModal.MaxSellOrderPrice
                };
                var priceRange = new Vector2Int(1, maxCoins / Mathf.Max(State.quantity, 1));
                var floatUnitPrice = Mathf.Clamp(State.unitPrice, priceRange.x, priceRange.y);
                var unitPrice = Mathf.RoundToInt(floatUnitPrice);
                SetUnitPrice(unitPrice);
                var count = Props.orderType switch
                {
                    MarketplaceModal.OrderType.Buy => maxCoins,
                    MarketplaceModal.OrderType.Sell => State.inventoryCount + State.orderQuantity
                };
                var quantityRange = Props.orderType switch
                {
                    MarketplaceModal.OrderType.Buy => new Vector2Int(count > 0 ? 1 : 0, count / Mathf.Max(unitPrice, 1)),
                    MarketplaceModal.OrderType.Sell => new Vector2Int(count > 0 ? 1 : 0, count)
                };
                var quantity = Mathf.Clamp(State.quantity, quantityRange.x, quantityRange.y);
                SetQuantity(quantity);

                var total = Mathf.RoundToInt(quantity * floatUnitPrice);

                var added = false;
                var newOrder = new MarketplaceModal.Order { unitPrice = unitPrice, total = quantity };
                var orders = new RishList<MarketplaceModal.Order>();
                foreach (var order in State.otherOrders)
                {
                    if (!added)
                    {
                        var shouldAdd = Props.orderType switch
                        {
                            MarketplaceModal.OrderType.Buy => newOrder.unitPrice < order.unitPrice,
                            MarketplaceModal.OrderType.Sell => newOrder.unitPrice > order.unitPrice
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

                MarketplaceModal.OrdersData buyOrders, sellOrders;
                if (Props.orderType == MarketplaceModal.OrderType.Buy)
                {
                    buyOrders = new MarketplaceModal.OrdersData
                    {
                        orders = orders,
                        highlight = MarketplaceModal.OrdersHighlightData.Price(unitPrice)
                    };
                    sellOrders = default;
                }
                else
                {
                    buyOrders = default;
                    sellOrders = new MarketplaceModal.OrdersData
                    {
                        orders = orders,
                        highlight = MarketplaceModal.OrdersHighlightData.Price(unitPrice)
                    };
                }

                return MarketplaceModal.Inspection.Create(
                    claimEntityId: Props.claimEntityId,
                    title: Props.orderType switch
                    {
                        MarketplaceModal.OrderType.Buy => "Edit Buy Order",
                        MarketplaceModal.OrderType.Sell => "Edit Sell Order"
                    },
                    itemId: State.itemId,
                    itemType: State.itemType,
                    type: Props.orderType,
                    quantity: new Children
                    {
                        MarketplaceModal.InspectionQuantity.Create(
                            title: "Unit Price",
                            value: unitPrice,
                            range: priceRange,
                            onChange: SappyState.SetUnitPrice),
                        MarketplaceModal.InspectionQuantity.Create(
                            title: "Quantity",
                            value: quantity,
                            range: quantityRange,
                            showMax: true,
                            onChange: SappyState.SetQuantity)
                    },
                    secondaryActionLabel: "Delete Order",
                    secondaryAction: Sappy.DeleteOrder,
                    mainActionLabel: Props.orderType switch
                    {
                        MarketplaceModal.OrderType.Buy => "Edit Buy Order",
                        MarketplaceModal.OrderType.Sell => "Edit Sell Order"
                    },
                    mainAction: Sappy.UpdateOrder,
                    mainActionDisabled: quantity <= 0 || (State.orderUnitPrice == unitPrice && State.orderQuantity == quantity),
                    goBackAction: SappyProps.GoBackAction,
                    buyOrders: buyOrders,
                    sellOrders: sellOrders);
            }

            [SapTarget]
            private void DeleteOrder()
            {
                GoBackAction();
                SpacetimeService.conn.Reducers.OrderCancel(new PlayerOrderCancelRequest { BuildingEntityId = Props.buildingEntityId, AuctionListingEntityId = Props.entityId });
            }

            [SapTarget]
            private void UpdateOrder()
            {
                GoBackAction();

                var request = new PlayerEditOrderRequest
                {
                    BuildingEntityId = Props.buildingEntityId,
                    Coins = State.unitPrice,
                    Quantity = State.quantity,
                    OrderEntityId = Props.entityId,
                };

                switch (Props.orderType)
                {
                    case MarketplaceModal.OrderType.Buy:
                        SpacetimeService.conn.Reducers.OrderEditBuyOrder(request);
                        break;
                    case MarketplaceModal.OrderType.Sell:
                        SpacetimeService.conn.Reducers.OrderEditSellOrder(request);
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }

            private void Setup(AuctionListingState state)
            {
                SetItemId(state.ItemId);
                SetItemType((ItemType)state.ItemType);
                SetOrderUnitPrice(state.PriceThreshold);
                SetOrderQuantity(state.Quantity);
            }

            private void OnOrderInsert(EventContext ctx, AuctionListingState newValue)
            {
                if (newValue.ItemType != (int)State.itemType || newValue.ItemId != State.itemId) return;

                AddOtherOrder(newValue);
            }
            private void OnOrderDelete(EventContext ctx, AuctionListingState oldValue)
            {
                if (oldValue.EntityId == Props.entityId)
                {
                    using (ManagedContext.New())
                    {
                        UIState.ShowTakeover(new SimpleTakeover
                        {
                            title = "Order fulfilled",
                            message = "The order you were editing got completely fulfilled.",
                            submitText = "Ok"
                        });
                    }
                    GoBackAction();
                    return;
                }
                if (oldValue.ItemType != (int)State.itemType || oldValue.ItemId != State.itemId) return;

                RemoveOtherOrder(oldValue);
            }
            private void OnOrderUpdate(EventContext ctx, AuctionListingState oldValue, AuctionListingState newValue)
            {
                if (newValue.EntityId == Props.entityId)
                {
                    Setup(newValue);
                    return;
                }

                if (newValue.ItemType == oldValue.ItemType && newValue.ItemId == oldValue.ItemId)
                {
                    if (newValue.ItemType == (int)State.itemType && newValue.ItemId == State.itemId && (newValue.Quantity != oldValue.Quantity || newValue.PriceThreshold != oldValue.PriceThreshold))
                    {
                        RemoveOtherOrder(oldValue);
                        AddOtherOrder(newValue);
                    }
                }
                else
                {
                    if (newValue.ItemType == (int)State.itemType && newValue.ItemId == State.itemId)
                    {
                        AddOtherOrder(newValue);
                    }
                    else if (oldValue.ItemType == (int)State.itemType && oldValue.ItemId == State.itemId)
                    {
                        RemoveOtherOrder(oldValue);
                    }
                }
            }

            private void OnInventoryUpdate(EventContext ctx, InventoryState oldValue, InventoryState newValue)
            {
                if (newValue.OwnerEntityId != Player.LocalEntityId || newValue.InventoryIndex != Props.inventoryIndex) return;

                SetupInventoryCount(newValue);
            }

            private void SetupOtherOrders(IEnumerable<AuctionListingState> orders)
            {
                SetOtherOrders(RishList<MarketplaceModal.Order>.Null);
                foreach (var order in orders)
                {
                    AddOtherOrder(order);
                }
            }

            private void AddOtherOrder(AuctionListingState state)
            {
                if (state.EntityId == Props.entityId) return;

                var newOrder = new MarketplaceModal.Order
                {
                    unitPrice = state.PriceThreshold,
                    total = state.Quantity
                };

                using (ManagedContext.New())
                {
                    var added = false;
                    var orders = new RishList<MarketplaceModal.Order>();
                    foreach (var order in State.otherOrders)
                    {
                        if (!added)
                        {
                            var shouldAdd = Props.orderType switch
                            {
                                MarketplaceModal.OrderType.Buy => newOrder.unitPrice < order.unitPrice,
                                MarketplaceModal.OrderType.Sell => newOrder.unitPrice > order.unitPrice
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

                    SetOtherOrders(orders);
                }
            }

            private void RemoveOtherOrder(AuctionListingState state)
            {
                if (state.EntityId == Props.entityId) return;

                var oldOrder = new MarketplaceModal.Order
                {
                    unitPrice = state.PriceThreshold,
                    total = state.Quantity
                };

                using (ManagedContext.New())
                {
                    var orders = new RishList<MarketplaceModal.Order>();
                    foreach (var order in State.otherOrders)
                    {
                        if (order.unitPrice == state.PriceThreshold)
                        {
                            if (order.total > oldOrder.total)
                            {
                                orders.Add(order - oldOrder);
                            }
                        }
                        else
                        {
                            orders.Add(order);
                        }
                    }

                    SetOtherOrders(orders);
                }
            }

            private void SetupInventoryCount(InventoryState state) => SetInventoryCount(Props.orderType switch
            {
                MarketplaceModal.OrderType.Buy => state.QuantityOfItem(1),
                MarketplaceModal.OrderType.Sell => state.QuantityOf(State.itemType, State.itemId)
            });
        }

        [RishValueType]
        public struct InspectionProps
        {
            public ulong entityId;
            public MarketplaceModal.OrderType orderType;
            public ulong claimEntityId;
            public ulong buildingEntityId;

            [IgnoreComparison]
            public Action goBackAction;

            public int inventoryIndex => orderType switch
            {
                MarketplaceModal.OrderType.Buy => 2,
                MarketplaceModal.OrderType.Sell => 0
            };
        }

        [RishValueType]
        public struct InspectionState
        {
            public int itemId;
            public ItemType itemType;
            public int orderUnitPrice; // Original value
            public int orderQuantity; // Original value
            public int unitPrice; // Edited value
            public int quantity; // Edited value
            public RishList<MarketplaceModal.Order> otherOrders;
            public int inventoryCount; // Wallet if buying, item if selling
        }
    }
}