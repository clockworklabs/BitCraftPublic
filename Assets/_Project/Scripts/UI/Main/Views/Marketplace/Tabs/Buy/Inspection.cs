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
    public partial class MarketplaceBuyTab
    {
        public partial class Inspection : RishElement<InspectionProps, InspectionState>, IMountingListener, IPropsListener<InspectionProps>
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.SellOrderState.OnInsert += OnSellOrderInsert;
                SpacetimeService.conn.Db.SellOrderState.OnDelete += OnSellOrderDelete;
                SpacetimeService.conn.Db.SellOrderState.OnUpdate += OnSellOrderUpdate;
                SpacetimeService.conn.Db.BuyOrderState.OnInsert += OnBuyOrderInsert;
                SpacetimeService.conn.Db.BuyOrderState.OnDelete += OnBuyOrderDelete;
                SpacetimeService.conn.Db.BuyOrderState.OnUpdate += OnBuyOrderUpdate;
                SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdate;

                SetupWallet(InventoryState.GetByOwner(Player.LocalEntityId, 2));
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.SellOrderState.OnInsert -= OnSellOrderInsert;
                SpacetimeService.conn.Db.SellOrderState.OnDelete -= OnSellOrderDelete;
                SpacetimeService.conn.Db.SellOrderState.OnUpdate -= OnSellOrderUpdate;
                SpacetimeService.conn.Db.BuyOrderState.OnInsert -= OnBuyOrderInsert;
                SpacetimeService.conn.Db.BuyOrderState.OnDelete -= OnBuyOrderDelete;
                SpacetimeService.conn.Db.BuyOrderState.OnUpdate -= OnBuyOrderUpdate;
                SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdate;
            }

            void IPropsListener<InspectionProps>.PropsDidChange(InspectionProps? prev)
            {
                if (prev.HasValue)
                {
                    var prevValue = prev.Value;
                    if (prevValue.claimEntityId == Props.claimEntityId && prevValue.itemType == Props.itemType && prevValue.itemId == Props.itemId) return;
                }

                SetupSellOrders(SpacetimeService.conn.Db.SellOrderState.Item.Filter((Props.itemId, (int)Props.itemType)));
                SetupBuyOrders(SpacetimeService.conn.Db.BuyOrderState.Item.Filter((Props.itemId, (int)Props.itemType)));
            }
            void IPropsListener<InspectionProps>.PropsWillChange() { }

            protected override Element Render()
            {
                var oldUnitPrice = State.unitPrice;
                var oldQuantity = State.quantity;

                var priceRange = new Vector2Int(1, Mathf.Max(State.wallet / Mathf.Max(State.quantity, 1), 1));
                var floatUnitPrice = State.creatingNewOne ? Mathf.Clamp(State.unitPrice, priceRange.x, priceRange.y) : State.unitPrice;
                var unitPrice = Mathf.RoundToInt(floatUnitPrice);
                SetUnitPrice(unitPrice);
                var quantityRange = State.creatingNewOne ? new Vector2Int(State.wallet > 0 ? 1 : 0, State.wallet / Mathf.Max(unitPrice, 1)) : new Vector2Int(0, State.maxInstantQuantity);
                var quantity = Mathf.Clamp(State.quantity, quantityRange.x, quantityRange.y);
                SetQuantity(quantity);
                var hasTotalIncreased = State.hasTotalIncreased || (oldQuantity != 0 && oldQuantity < State.quantity) || (oldUnitPrice != 0 && oldUnitPrice < State.unitPrice);
                SetHasTotalIncreased(hasTotalIncreased);

                var total = Mathf.RoundToInt(quantity * floatUnitPrice);

                RishList<MarketplaceModal.Order> buyOrders;
                if (State.creatingNewOne)
                {
                    var added = false;
                    var newOrder = new MarketplaceModal.Order { unitPrice = unitPrice, total = quantity };
                    buyOrders = new RishList<MarketplaceModal.Order>();
                    foreach (var order in State.buyOrders)
                    {
                        if (!added && order.unitPrice < newOrder.unitPrice)
                        {
                            buyOrders.Add(newOrder);
                            added = true;
                        }

                        if (!added && order.unitPrice == newOrder.unitPrice)
                        {
                            buyOrders.Add(order + newOrder);
                            added = true;
                        }
                        else
                        {
                            buyOrders.Add(order);
                        }
                    }

                    if (!added)
                    {
                        buyOrders.Add(newOrder);
                    }
                }
                else
                {
                    buyOrders = State.buyOrders;
                }

                return MarketplaceModal.Inspection.Create(
                    claimEntityId: Props.claimEntityId,
                    title: State.creatingNewOne ? "Create Buy Order" : "Buy",
                    itemId: Props.itemId,
                    itemType: Props.itemType,
                    type: MarketplaceModal.OrderType.Buy,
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
                                onChange: Sappy.SetQuantityFromSlider)
                        }
                        : new Children
                        {
                            MarketplaceModal.InspectionQuantity.Create(
                                title: "Quantity",
                                value: quantity,
                                range: quantityRange,
                                showMax: true,
                                onChange: Sappy.SetQuantityFromSlider),
                            MarketplaceModal.InspectionNumbers.Create(title: "Average Unit Price", value: unitPrice)
                        },
                    extraMessage: !MarketplaceModal.CanCreateListing(Props.itemType, Props.itemId)
                        ? "New marketplace listings are disabled for this item. Existing orders can still be filled."
                        : State.creatingNewOne
                        ? null
                        : State.sellOrders.Count <= 0
                            ? "No sell orders. Create a buy order at desired price."
                            : "Too expensive? Create a buy order at desired price.",
                    isExtraActionPrimary: State.sellOrders.Count <= 0,
                    extraActionLabel: MarketplaceModal.CanCreateListing(Props.itemType, Props.itemId) ? "Create Buy Order" : null,
                    extraAction: Sappy.StartCreatingNewOrder,
                    mainActionLabel: State.creatingNewOne ? "Create buy order" : "Buy now for",
                    mainActionHexCoins: State.creatingNewOne ? null : total,
                    mainAction: Sappy.OnAction,
                    mainActionDisabled: quantity <= 0 || total <= 0 || (State.creatingNewOne && !MarketplaceModal.CanCreateListing(Props.itemType, Props.itemId)),
                    goBackAction: Sappy.GoBack,
                    buyOrders: new MarketplaceModal.OrdersData
                    {
                        orders = buyOrders,
                        highlight = State.creatingNewOne ? MarketplaceModal.OrdersHighlightData.Price(unitPrice) : default
                    },
                    sellOrders: new MarketplaceModal.OrdersData
                    {
                        orders = State.sellOrders,
                        highlight = State.creatingNewOne ? MarketplaceModal.OrdersHighlightData.Order(quantity, unitPrice) : MarketplaceModal.OrdersHighlightData.Total(quantity)
                    });
            }

            [SapTarget]
            private void StartCreatingNewOrder()
            {
                if (!MarketplaceModal.CanCreateListing(Props.itemType, Props.itemId)) return;
                SetCreatingNewOne(true);
                SetUnitPrice(Mathf.Max(
                    State.buyOrders.Count > 0 ? State.highestBuyOrderUnitPrice :
                    State.sellOrders.Count > 0 ? State.lowestSellOrderUnitPrice - 1 : 1,
                    1
                ));
            }

            [SapTarget]
            private void GoBack()
            {
                if (State.creatingNewOne && State.sellOrders.Count > 0)
                {
                    SetCreatingNewOne(false);
                    return;
                }

                Props.goBackAction?.Invoke();
            }

            [SapTarget]
            private void OnAction()
            {
                if (State.creatingNewOne && !MarketplaceModal.CanCreateListing(Props.itemType, Props.itemId)) return;
                var unitPrice = 0;
                var coinsSpent = 0;
                if (State.creatingNewOne)
                {
                    unitPrice = Mathf.RoundToInt(State.unitPrice);
                    coinsSpent = State.quantity * unitPrice;
                }
                else
                {
                    var remaining = State.quantity;
                    foreach (var sellOrder in State.sellOrders.OrderBy(x => x.unitPrice))
                    {
                        var quantity = Mathf.Min(remaining, sellOrder.total);
                        coinsSpent += quantity * sellOrder.unitPrice;
                        remaining -= quantity;
                        unitPrice = sellOrder.unitPrice;    // highest value of all orders
                        if (remaining <= 0)
                        {
                            break;
                        }
                    }
                }

                var request = new PlayerPostOrderRequest
                {
                    BuildingEntityId = Props.buildingEntityId,
                    MaxUnitPrice = unitPrice,
                    ItemId = Props.itemId,
                    ItemType = Props.itemType,
                    Quantity = State.quantity,
                    PersistOrder = State.creatingNewOne,
                    CoinsSpent = coinsSpent,
                };

                if (!State.hasTotalIncreased)
                {
                    SpacetimeService.conn.Reducers.OrderPostBuyOrder(request);
                    Props.goBackAction?.Invoke(); // TODO: Do we want this?
                    return;
                }

                using (ManagedContext.New())
                {
                    UIState.ShowTakeover(new SimpleTakeover
                    {
                        title = "Price has increased",
                        message =
                            $"The price for the selected quantity has increased, are you sure you wish to buy {{0}} items for a total of {{1}}?|~{State.quantity}|~{unitPrice}",
                        submitText = "Buy",
                        irreversible = true,
                        submitAction = () =>
                        {
                            SpacetimeService.conn.Reducers.OrderPostBuyOrder(request);
                            Props.goBackAction?.Invoke(); // TODO: Do we want this?
                        },
                        showCancel = true,
                        cancelText = "Cancel",
                    });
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

            private void OnInventoryUpdate(EventContext ctx, InventoryState oldValue, InventoryState newValue)
            {
                if (newValue.OwnerEntityId != Player.LocalEntityId || newValue.InventoryIndex != 2) return;

                SetupWallet(newValue);
            }

            private void SetupSellOrders(IEnumerable<AuctionListingState> orders)
            {
                RishSetSellOrders(RishList<MarketplaceModal.Order>.Null);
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

                using (ManagedContext.New())
                {
                    var orders = new RishList<MarketplaceModal.Order>();
                    var lowestUnitPrice = int.MaxValue;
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
                    SetLowestSellOrderUnitPrice(lowestUnitPrice);
                }
            }

            private void SetupBuyOrders(IEnumerable<AuctionListingState> orders)
            {
                SetBuyOrders(RishList<MarketplaceModal.Order>.Null);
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

                using (ManagedContext.New())
                {
                    var orders = new RishList<MarketplaceModal.Order>();
                    var highestUnitPrice = int.MinValue;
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
                    SetHighestBuyOrderUnitPrice(highestUnitPrice);
                }
            }

            private void SetupWallet(InventoryState state) => SetWallet(state.QuantityOfItem(1));

            private void SetCreatingNewOne(bool value)
            {
                RishSetCreatingNewOne(value);

                if (value)
                {
                    SetUnitPrice(Mathf.Max(1, State.unitPrice));
                    if (State is { quantity: <= 0, wallet: > 0 })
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
            private void SetQuantityFromSlider(int value)
            {
                SetQuantity(value);
                SetHasTotalIncreased(false);
            }

            private void SetQuantity(int value)
            {
                if (!State.creatingNewOne)
                {
                    if (value > 0)
                    {
                        var total = 0;
                        var quantity = value;
                        for (int i = 0, n = State.sellOrders.Count; i < n && quantity > 0; i++)
                        {
                            var order = State.sellOrders[i];
                            var amount = Mathf.Min(quantity, order.total);
                            total += amount * order.unitPrice;
                            quantity -= amount;
                        }

                        SetUnitPrice(total / (float)(value - quantity));
                    }
                    else
                    {
                        SetUnitPrice(0);
                    }
                }

                RishSetQuantity(value);
            }

            private void SetWallet(int value)
            {
                RishSetWallet(value);

                SetupMaxInstantQuantity();
            }
            private void SetSellOrders(RishList<MarketplaceModal.Order> value)
            {
                RishSetSellOrders(value);

                SetupMaxInstantQuantity();
            }

            private void SetupMaxInstantQuantity()
            {
                var remaining = State.wallet;
                var count = 0;
                for (int i = 0, n = State.sellOrders.Count; i < n && remaining > 0; i++)
                {
                    var order = State.sellOrders[i];
                    var maxQuantity = Mathf.Min(remaining / order.unitPrice, order.total);
                    count += maxQuantity;
                    remaining -= maxQuantity * order.unitPrice;
                }

                SetMaxInstantQuantity(count);
            }

            [SapTarget]
            private void SetUnitPrice(int value) => SetUnitPrice((float)value);
        }

        [RishValueType]
        public struct InspectionProps
        {
            public ulong buildingEntityId;
            public ulong claimEntityId;
            public int itemId;
            public ItemType itemType;

            [IgnoreComparison]
            public Action goBackAction;
        }

        [RishValueType]
        public struct InspectionState
        {
            public bool creatingNewOne;
            public float unitPrice;
            public int quantity;
            public RishList<MarketplaceModal.Order> sellOrders;
            public RishList<MarketplaceModal.Order> buyOrders;
            public int wallet;
            public int maxInstantQuantity;
            public int highestBuyOrderUnitPrice;
            public int lowestSellOrderUnitPrice;
            public bool hasTotalIncreased;
        }
    }
}