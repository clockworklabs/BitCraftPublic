using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class MarketplaceSellTab
    {
        public partial class Inspection : RishElement<InspectionProps, InspectionState>, IMountingListener, IPropsListener<InspectionProps>
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.BuyOrderState.OnInsert += OnBuyOrderInsert;
                SpacetimeService.conn.Db.BuyOrderState.OnDelete += OnBuyOrderDelete;
                SpacetimeService.conn.Db.BuyOrderState.OnUpdate += OnBuyOrderUpdate;
                SpacetimeService.conn.Db.SellOrderState.OnInsert += OnSellOrderInsert;
                SpacetimeService.conn.Db.SellOrderState.OnDelete += OnSellOrderDelete;
                SpacetimeService.conn.Db.SellOrderState.OnUpdate += OnSellOrderUpdate;
                SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.BuyOrderState.OnInsert -= OnBuyOrderInsert;
                SpacetimeService.conn.Db.BuyOrderState.OnDelete -= OnBuyOrderDelete;
                SpacetimeService.conn.Db.BuyOrderState.OnUpdate -= OnBuyOrderUpdate;
                SpacetimeService.conn.Db.SellOrderState.OnInsert -= OnSellOrderInsert;
                SpacetimeService.conn.Db.SellOrderState.OnDelete -= OnSellOrderDelete;
                SpacetimeService.conn.Db.SellOrderState.OnUpdate -= OnSellOrderUpdate;
                SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdate;
            }

            void IPropsListener<InspectionProps>.PropsDidChange(InspectionProps? prev)
            {
                if (prev.HasValue)
                {
                    var prevValue = prev.Value;
                    if (prevValue.claimEntityId == Props.claimEntityId && prevValue.itemType == Props.itemType && prevValue.itemId == Props.itemId) return;
                }
                SetupInventoryCount();
                SetupBuyOrders(SpacetimeService.conn.Db.BuyOrderState.Item.Filter((Props.itemId, (int)Props.itemType)));
                SetupSellOrders(SpacetimeService.conn.Db.SellOrderState.Item.Filter((Props.itemId, (int)Props.itemType)));
            }
            void IPropsListener<InspectionProps>.PropsWillChange() { }

            protected override Element Render()
            {
                var priceRange = new Vector2Int(1, MarketplaceModal.MaxSellOrderPrice / Mathf.Max(State.quantity, 1));
                var unitPrice = State.creatingNewOne ? Mathf.Clamp(State.unitPrice, priceRange.x, priceRange.y) : State.unitPrice;
                SetUnitPrice(unitPrice);
                var quantityRange = State.creatingNewOne ? new Vector2Int(State.inventoryCount > 0 ? 1 : 0, State.inventoryCount) : new Vector2Int(0, State.maxInstantQuantity);
                var quantity = Mathf.Clamp(State.quantity, quantityRange.x, quantityRange.y);
                SetQuantity(quantity);

                var longTotal = (long)(quantity * State.doubleUnitPrice);
                var total = longTotal switch
                {
                    < 0 => 0,
                    > MarketplaceModal.MaxSellOrderPrice => MarketplaceModal.MaxSellOrderPrice,
                    _ => (int)longTotal
                };

                RishList<MarketplaceModal.Order> sellOrders;
                if (State.creatingNewOne)
                {
                    var added = false;
                    var newOrder = new MarketplaceModal.Order { unitPrice = unitPrice, total = quantity };
                    sellOrders = new RishList<MarketplaceModal.Order>();
                    foreach (var order in State.sellOrders)
                    {
                        if (!added && order.unitPrice > newOrder.unitPrice)
                        {
                            sellOrders.Add(newOrder);
                            added = true;
                        }

                        if (!added && order.unitPrice == newOrder.unitPrice)
                        {
                            sellOrders.Add(order + newOrder);
                            added = true;
                        }
                        else
                        {
                            sellOrders.Add(order);
                        }
                    }

                    if (!added)
                    {
                        sellOrders.Add(newOrder);
                    }
                }
                else
                {
                    sellOrders = State.sellOrders;
                }

                return MarketplaceModal.Inspection.Create(
                    claimEntityId: Props.claimEntityId,
                    title: State.creatingNewOne ? "Create Sell Order" : "Sell",
                    itemId: Props.itemId,
                    itemType: Props.itemType,
                    type: MarketplaceModal.OrderType.Sell,
                    quantity: State.creatingNewOne
                        ? new Children
                        {
                            MarketplaceModal.InspectionQuantity.Create(
                                title: "Unit Price",
                                value: unitPrice,
                                range: priceRange,
                                onChange: Sappy.SetUnitPrice),
                            MarketplaceModal.InspectionQuantity.Create(
                                title: "Quantity",
                                value: quantity,
                                range: quantityRange,
                                showMax: true,
                                onChange: Sappy.SetQuantity)
                        }
                        : new Children
                        {
                            MarketplaceModal.InspectionQuantity.Create(
                                title: "Quantity",
                                value: quantity,
                                range: quantityRange,
                                showMax: true,
                                onChange: Sappy.SetQuantity),
                            MarketplaceModal.InspectionNumbers.Create(title: "Average Unit Price", value: unitPrice)
                        },
                    extraMessage: !MarketplaceModal.CanCreateListing(Props.itemType, Props.itemId)
                        ? "New marketplace listings are disabled for this item. Existing orders can still be filled."
                        : State.creatingNewOne
                        ? null
                        : State.buyOrders.Count <= 0
                            ? "No buy orders. Create a sell order at desired price."
                            : "Too cheap? Create a sell order at desired price.",
                    isExtraActionPrimary: State.buyOrders.Count <= 0,
                    extraActionLabel: MarketplaceModal.CanCreateListing(Props.itemType, Props.itemId) ? "Create Sell Order" : null,
                    extraAction: Sappy.StartCreatingNewOrder,
                    mainActionLabel: State.creatingNewOne ? "Create sell order" : "Sell now for",
                    mainActionHexCoins: State.creatingNewOne ? null : State.quantity * State.unitPrice,
                    mainAction: Sappy.OnAction,
                    mainActionDisabled: quantity <= 0 || total <= 0 || (State.creatingNewOne && !MarketplaceModal.CanCreateListing(Props.itemType, Props.itemId)),
                    goBackAction: Sappy.GoBack,
                    buyOrders: new MarketplaceModal.OrdersData
                    {
                        orders = State.buyOrders,
                        highlight = State.creatingNewOne ? MarketplaceModal.OrdersHighlightData.Order(quantity, unitPrice) : MarketplaceModal.OrdersHighlightData.Total(quantity)
                    },
                    sellOrders: new MarketplaceModal.OrdersData
                    {
                        orders = sellOrders,
                        highlight = State.creatingNewOne ? MarketplaceModal.OrdersHighlightData.Price(unitPrice) : default
                    });
            }

            [SapTarget]
            private void StartCreatingNewOrder()
            {
                if (!MarketplaceModal.CanCreateListing(Props.itemType, Props.itemId)) return;
                SetCreatingNewOne(true);
                SetUnitPrice(Mathf.Max(
                    State.sellOrders.Count > 0 ? State.lowestSellOrderUnitPrice :
                    State.buyOrders.Count > 0 ? State.highestBuyOrderUnitPrice + 1 : 1,
                    1
                ));
            }

            [SapTarget]
            private void GoBack()
            {
                if (State.creatingNewOne && State.buyOrders.Count > 0)
                {
                    SetCreatingNewOne(false);
                    return;
                }

                GoBackAction();
            }

            [SapTarget]
            private void OnAction()
            {
                if (State.creatingNewOne && !MarketplaceModal.CanCreateListing(Props.itemType, Props.itemId)) return;
                int unitPrice;
                if (State.creatingNewOne)
                {
                    unitPrice = Mathf.RoundToInt(State.unitPrice);
                }
                else
                {
                    unitPrice = 0;
                    var remaining = State.quantity;
                    for (int i = 0, n = State.buyOrders.Count; i < n && remaining > 0; i++)
                    {
                        var order = State.buyOrders[i];
                        remaining -= order.total;
                        unitPrice = order.unitPrice;
                    }
                }

                var request = new PlayerPostOrderRequest
                {
                    BuildingEntityId = Props.buildingEntityId,
                    MaxUnitPrice = unitPrice,
                    ItemId = Props.itemId,
                    ItemType = Props.itemType,
                    Quantity = State.quantity,
                    PersistOrder = State.creatingNewOne
                };

                SpacetimeService.conn.Reducers.OrderPostSellOrder(request);

                GoBackAction(); // TODO: Do we want this?
            }

            private void OnBuyOrderInsert(EventContext ctx, AuctionListingState newValue)
            {
                if (newValue.ItemType != (int)Props.itemType || newValue.ItemId != Props.itemId) return;

                AddBuyOrder(newValue);
            }
            private void OnBuyOrderDelete(EventContext ctx, AuctionListingState oldValue)
            {
                if (oldValue.ItemType != (int)Props.itemType || oldValue.ItemId != Props.itemId) return;

                RemoveBuyOrder(oldValue);
            }
            private void OnBuyOrderUpdate(EventContext ctx, AuctionListingState oldValue, AuctionListingState newValue)
            {
                if (newValue.ItemType == oldValue.ItemType && newValue.ItemId == oldValue.ItemId)
                {
                    if (newValue.ItemType == (int)Props.itemType && newValue.ItemId == Props.itemId && (newValue.Quantity != oldValue.Quantity || newValue.PriceThreshold != oldValue.PriceThreshold))
                    {
                        RemoveBuyOrder(oldValue);
                        AddBuyOrder(newValue);
                    }
                }
                else
                {
                    if (newValue.ItemType == (int)Props.itemType && newValue.ItemId == Props.itemId)
                    {
                        AddBuyOrder(newValue);
                    }
                    else if (oldValue.ItemType == (int)Props.itemType && oldValue.ItemId == Props.itemId)
                    {
                        RemoveBuyOrder(oldValue);
                    }
                }
            }

            private void OnSellOrderInsert(EventContext ctx, AuctionListingState newValue)
            {
                if (newValue.ItemType != (int)Props.itemType || newValue.ItemId != Props.itemId) return;

                AddSellOrder(newValue);
            }
            private void OnSellOrderDelete(EventContext ctx, AuctionListingState oldValue)
            {
                if (oldValue.ItemType != (int)Props.itemType || oldValue.ItemId != Props.itemId) return;

                RemoveSellOrder(oldValue);
            }
            private void OnSellOrderUpdate(EventContext ctx, AuctionListingState oldValue, AuctionListingState newValue)
            {
                if (newValue.ItemType == oldValue.ItemType && newValue.ItemId == oldValue.ItemId)
                {
                    if (newValue.ItemType == (int)Props.itemType && newValue.ItemId == Props.itemId && (newValue.Quantity != oldValue.Quantity || newValue.PriceThreshold != oldValue.PriceThreshold))
                    {
                        RemoveSellOrder(oldValue);
                        AddSellOrder(newValue);
                    }
                }
                else
                {
                    if (newValue.ItemType == (int)Props.itemType && newValue.ItemId == Props.itemId)
                    {
                        AddSellOrder(newValue);
                    }
                    else if (oldValue.ItemType == (int)Props.itemType && oldValue.ItemId == Props.itemId)
                    {
                        RemoveSellOrder(oldValue);
                    }
                }
            }

            private void OnInventoryUpdate(EventContext ctx, InventoryState oldValue, InventoryState newValue)
            {
                if (!Props.inventories.Contains(newValue.EntityId)) return;

                RemoveInventoryCount(oldValue);
                AddInventoryCount(newValue);
            }

            private void SetupBuyOrders(IEnumerable<AuctionListingState> orders)
            {
                RishSetBuyOrders(RishList<MarketplaceModal.Order>.Null);
                foreach (var order in orders)
                {
                    AddBuyOrder(order);
                }
            }

            private void AddBuyOrder(AuctionListingState state)
            {
                var newOrder = new MarketplaceModal.Order
                {
                    unitPrice = state.PriceThreshold,
                    total = state.Quantity
                };

                SetHighestBuyOrderUnitPrice(State.buyOrders.Count > 0 ? Mathf.Max(State.highestBuyOrderUnitPrice, newOrder.unitPrice) : newOrder.unitPrice);

                using (ManagedContext.New())
                {
                    var added = false;
                    var orders = new RishList<MarketplaceModal.Order>();
                    foreach (var order in State.buyOrders)
                    {
                        if (!added && order.unitPrice < newOrder.unitPrice)
                        {
                            orders.Add(newOrder);
                            added = true;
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

                    SetBuyOrders(orders);
                }
            }

            private void RemoveBuyOrder(AuctionListingState state)
            {
                var oldOrder = new MarketplaceModal.Order
                {
                    unitPrice = state.PriceThreshold,
                    total = state.Quantity
                };

                var highestUnitPrice = int.MinValue;
                using (ManagedContext.New())
                {
                    var orders = new RishList<MarketplaceModal.Order>();
                    foreach (var order in State.buyOrders)
                    {
                        MarketplaceModal.Order newOrder;
                        if (order.unitPrice == state.PriceThreshold)
                        {
                            if (order.total <= oldOrder.total) continue;
                            newOrder = order - oldOrder;
                        }
                        else
                        {
                            newOrder = order;
                        }
                        highestUnitPrice = Mathf.Max(newOrder.unitPrice, highestUnitPrice);
                        orders.Add(newOrder);
                    }
                    SetBuyOrders(orders);
                }

                SetHighestBuyOrderUnitPrice(highestUnitPrice);
            }

            private void SetupSellOrders(IEnumerable<AuctionListingState> orders)
            {
                SetSellOrders(RishList<MarketplaceModal.Order>.Null);
                foreach (var order in orders)
                {
                    AddSellOrder(order);
                }
            }

            private void AddSellOrder(AuctionListingState state)
            {
                var newOrder = new MarketplaceModal.Order
                {
                    unitPrice = state.PriceThreshold,
                    total = state.Quantity
                };

                SetLowestSellOrderUnitPrice(State.sellOrders.Count > 0 ? Mathf.Min(State.lowestSellOrderUnitPrice, newOrder.unitPrice) : newOrder.unitPrice);

                using (ManagedContext.New())
                {
                    var added = false;
                    var orders = new RishList<MarketplaceModal.Order>();
                    foreach (var order in State.sellOrders)
                    {
                        if (!added && order.unitPrice > newOrder.unitPrice)
                        {
                            orders.Add(newOrder);
                            added = true;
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

                    SetSellOrders(orders);
                }
            }

            private void RemoveSellOrder(AuctionListingState state)
            {
                var oldOrder = new MarketplaceModal.Order
                {
                    unitPrice = state.PriceThreshold,
                    total = state.Quantity
                };

                var lowestUnitPrice = int.MaxValue;
                using (ManagedContext.New())
                {
                    var orders = new RishList<MarketplaceModal.Order>();
                    foreach (var order in State.sellOrders)
                    {
                        MarketplaceModal.Order newOrder;
                        if (order.unitPrice == state.PriceThreshold)
                        {
                            if (order.total <= oldOrder.total) continue;
                            newOrder = order - oldOrder;
                        }
                        else
                        {
                            newOrder = order;
                        }
                        lowestUnitPrice = Mathf.Min(newOrder.unitPrice, lowestUnitPrice);
                        orders.Add(newOrder);
                    }

                    SetSellOrders(orders);
                }

                SetLowestSellOrderUnitPrice(lowestUnitPrice);
            }

            private void SetupInventoryCount()
            {
                var count = 0;
                foreach (var entityId in Props.inventories)
                {
                    if (InventoryState.TryGet(entityId, out var state))
                    {
                        AddInventoryCount(state);
                    }
                }
            }
            private void AddInventoryCount(InventoryState state) => SetInventoryCount(State.inventoryCount + state.QuantityOf(Props.itemType, Props.itemId));
            private void RemoveInventoryCount(InventoryState state) => SetInventoryCount(State.inventoryCount - state.QuantityOf(Props.itemType, Props.itemId));

            private void SetCreatingNewOne(bool value)
            {
                RishSetCreatingNewOne(value);

                if (value)
                {
                    SetUnitPrice(Mathf.Max(1, State.unitPrice));
                    if (State is { quantity: <= 0, inventoryCount: > 0 })
                    {
                        SetQuantity(1);
                    }
                }
                else
                {
                    SetQuantity(Mathf.Min(State.quantity, State.maxInstantQuantity));
                }
            }

            [SapTarget]
            private void SetQuantity(int value)
            {
                if (!State.creatingNewOne)
                {
                    if (value > 0)
                    {
                        var total = 0;
                        var quantity = value;
                        for (int i = 0, n = State.buyOrders.Count; i < n && quantity > 0; i++)
                        {
                            var order = State.buyOrders[i];
                            var amount = Mathf.Min(quantity, order.total);
                            total += amount * order.unitPrice;
                            quantity -= amount;
                        }

                        SetUnitPrice(total / (double)(value - quantity));
                    }
                    else
                    {
                        SetUnitPrice(0);
                    }
                }

                RishSetQuantity(value);
            }

            private void SetInventoryCount(int value)
            {
                RishSetInventoryCount(value);

                SetupMaxInstantQuantity();
            }
            private void SetBuyOrders(RishList<MarketplaceModal.Order> value)
            {
                RishSetBuyOrders(value);

                SetupMaxInstantQuantity();
            }

            private void SetupMaxInstantQuantity()
            {
                var remaining = State.inventoryCount;
                var count = 0;
                for (int i = 0, n = State.buyOrders.Count; i < n && remaining > 0; i++)
                {
                    var order = State.buyOrders[i];
                    var amount = Mathf.Min(remaining, order.total);
                    count += amount;
                    remaining -= amount;
                }

                SetMaxInstantQuantity(count);
            }

            [SapTarget]
            private void SetUnitPrice(int value)
            {
                RishSetUnitPrice(value);
                SetDoubleUnitPrice(value);
            }
            private void SetUnitPrice(double value)
            {
                RishSetUnitPrice((int)value);
                SetDoubleUnitPrice(value);
            }
        }

        [RishValueType]
        public struct InspectionProps
        {
            public ulong buildingEntityId;
            public ulong claimEntityId;
            public int itemId;
            public ItemType itemType;
            public RishList<ulong> inventories;

            [IgnoreComparison]
            public Action goBackAction;
        }

        [RishValueType]
        public struct InspectionState
        {
            public bool creatingNewOne;
            public int unitPrice;
            public double doubleUnitPrice;
            public int quantity;
            public RishList<MarketplaceModal.Order> buyOrders;
            public RishList<MarketplaceModal.Order> sellOrders;
            public int inventoryCount;
            public int maxInstantQuantity;
            public int highestBuyOrderUnitPrice;
            public int lowestSellOrderUnitPrice;
        }
    }
}
