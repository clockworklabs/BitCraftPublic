using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class MarketShopListing : RishElement<MarketModeShopListingProps, MarketModeShopListingState>, IMountingListener, IPropsListener
    {
        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.TradeOrderState.OnUpdate += OnTradeOrderUpdate;
            SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdate;
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.TradeOrderState.OnUpdate -= OnTradeOrderUpdate;
            SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdate;
        }

        void IPropsListener.PropsDidChange()
        {
            InitialSetup();
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render()
        {
            if (!State.loaded)
            {
                return ShopListing.Create();
            }

            var shopStock = Props.isNPCStore
                ? State.buyRemainingStock
                : State.shopStock;
            var shopTotal = Props.isNPCStore
                ? State.sellRemainingStock
                : int.MaxValue;

            var offerName = State.offer.GetName();

            var offers = HStack.Create(
                className: "listing-asking-price",
                gap: 2,
                children: new Children
                {
                    VStack.Create(
                        className: new ClassName
                        {
                            "flex-basis-50",
                            "justify-content-end",
                            "align-items-center",
                            "text-center"
                        },
                        gap: 2,
                        children: new Children
                        {
                            Props.sellTradeOrderEntityId != 0
                                ? HStack.Create(
                                    className: "align-items-center",
                                    gap: 2,
                                    children: new Children
                                    {
                                        Image.Create(
                                            spriteAddress: "Items/HexCoin",
                                            width: 28,
                                            height: 28),
                                        P.Create(text: QuantityFormat.Format(State.buyPrice))
                                    })
                                : Element.Null,
                            Props.editable || Props.viewOnlyMode
                                ? H6.Create(
                                    className: new ClassName
                                    {
                                        "py-2",
                                        !Props.editable && !State.canBuy
                                            ? "alpha-2"
                                            : default
                                    },
                                    text: Props.editable ? "Selling for" : "Buy")
                                : StopPointerDownPropagation.Create(
                                    content: SmallButton.Create(
                                        className: "align-self-stretch",
                                        label: "Buy",
                                        disabled: !State.canBuy,
                                        action: Buy))
                        }),
                    VStack.Create(
                        className: new ClassName
                        {
                            "flex-basis-50",
                            "justify-content-end",
                            "align-items-center",
                            "text-center"
                        },
                        gap: 2,
                        children: new Children
                        {
                            Props.buyTradeOrderEntityId != 0
                                ? HStack.Create(
                                    className: "align-items-center",
                                    gap: 2,
                                    children: new Children
                                    {
                                        Image.Create(
                                            spriteAddress: "Items/HexCoin",
                                            width: 28,
                                            height: 28),
                                        P.Create(text: QuantityFormat.Format(State.sellPrice))
                                    })
                                : Element.Null,
                            Props.editable || Props.viewOnlyMode
                                ? H6.Create(
                                    className: new ClassName
                                    {
                                        "py-2",
                                        !Props.editable && !State.canSell
                                            ? "alpha-2"
                                            : default
                                    },
                                    text: Props.editable ? "Buying for" : "Sell")
                                : StopPointerDownPropagation.Create(
                                    content: SmallButton.Create(
                                        className: "align-self-stretch",
                                        label: "Sell",
                                        disabled: !State.canSell,
                                        action: Sell))
                        })
            });

            var requirements = HStack.Create(
                className: "listing-asking-price",
                gap: 2,
                children: new Children
                {
                    VStack.Create(
                        className: new ClassName
                        {
                            "flex-basis-50",
                            "justify-content-end",
                            "align-items-center",
                            "text-center"
                        },
                        gap: 2,
                        children: new Children
                        {
                            Props.sellTradeOrderEntityId != 0
                                ? HStack.Create(
                                    className: "align-items-center",
                                    gap: 2,
                                    children: new Children
                                    {
                                        Image.Create(
                                            spriteAddress: "Items/HexCoin",
                                            width: 28,
                                            height: 28),
                                        P.Create(text: QuantityFormat.Format(State.buyPrice))
                                    })
                                : Element.Null,
                            Props.editable || Props.viewOnlyMode
                                ? H6.Create(
                                    className: new ClassName
                                    {
                                        "py-2",
                                        !Props.editable && !State.canBuy
                                            ? "alpha-2"
                                            : default
                                    },
                                    text: Props.editable ? "Selling for" : "Buy")
                                : StopPointerDownPropagation.Create(
                                    content: SmallButton.Create(
                                        className: "align-self-stretch",
                                        label: "Buy",
                                        disabled: !State.canBuy,
                                        action: Buy))
                        }),
                    VStack.Create(
                        className: new ClassName
                        {
                            "flex-basis-50",
                            "justify-content-end",
                            "align-items-center",
                            "text-center"
                        },
                        gap: 2,
                        children: new Children
                        {
                            Props.buyTradeOrderEntityId != 0
                                ? HStack.Create(
                                    className: "align-items-center",
                                    gap: 2,
                                    children: new Children
                                    {
                                        Image.Create(
                                            spriteAddress: "Items/HexCoin",
                                            width: 28,
                                            height: 28),
                                        P.Create(text: QuantityFormat.Format(State.sellPrice))
                                    })
                                : Element.Null,
                            Props.editable || Props.viewOnlyMode
                                ? H6.Create(
                                    className: new ClassName
                                    {
                                        "py-2",
                                        !Props.editable && !State.canSell
                                            ? "alpha-2"
                                            : default
                                    },
                                    text: Props.editable ? "Buying for" : "Sell")
                                : StopPointerDownPropagation.Create(
                                    content: SmallButton.Create(
                                        className: "align-self-stretch",
                                        label: "Sell",
                                        disabled: !State.canSell,
                                        action: Sell))
                        })
                });

            return ShopListing.Create(
                disabled: !Props.editable || Props.viewOnlyMode,
                renderDisabledAsNormal: !Props.viewOnlyMode,
                isNPCStore: Props.isNPCStore,
                shopStock: shopStock,
                shopTotal: shopTotal,
                offerName: offerName,
                offersContent: offers,
                requirementsContent: requirements,
                clickAction: Edit
            );
        }

        private void Sell() => RequestManager.Shared.AcceptTravelerTradeOrder(Props.buyTradeOrderEntityId, Props.shopEntityId, 1);
        private void Buy() => RequestManager.Shared.AcceptTravelerTradeOrder(Props.sellTradeOrderEntityId, Props.shopEntityId, 1);
        private void Edit() => Props.editAction?.Invoke(Props.buyTradeOrderEntityId, Props.sellTradeOrderEntityId);

        private void OnTradeOrderUpdate(EventContext dbEvent, TradeOrderState oldValue, TradeOrderState newValue)
        {
            if (newValue.EntityId == Props.buyTradeOrderEntityId)
            {
                SetupBuyOrder(newValue);
            }
            else if (newValue.EntityId == Props.sellTradeOrderEntityId)
            {
                SetupSellOrder(newValue);
            }
        }

        private void OnInventoryUpdate(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
        {
            if (Props.editable)
            {
                return;
            }

            if (newValue.OwnerEntityId == Props.shopEntityId)
            {
                SetupShopInventory(InventoryState.GetAllByOwner(Props.shopEntityId));
                return;
            }

            var building = BuildingState.Get(Props.shopEntityId);
            var inventories = building != null ? InventoryState.GetNearbyPlayerInventories(Player.Local, building)
                : InventoryState.GetNearbyPlayerInventories(Player.Local, DeployableStateV2.Get(Props.shopEntityId));
            if (inventories.Any(x => x.EntityId == newValue.EntityId))
            {
                SetupPlayerInventory(inventories.ToArray());
            }
        }

        private void SetupPlayerInventory(InventoryState[] results)
        {
            SetPlayerStock(results?.Sum(a => a?.QuantityOf(State.offer.type, State.offer.id) ?? 0) ?? 0);
            SetPlayerWallet(results?.Sum(a => a?.QuantityOfItem(TradeOrderState.MarketModeCurrencyId) ?? 0) ?? 0);
        }

        private void SetupShopInventory(List<InventoryState> states)
        {
            SetShopStock(states?.Sum(state => state?.QuantityOf(State.offer.type, State.offer.id) ?? 0) ?? 0);
        }

        private void SetupBuyOrder(TradeOrderState state)
        {
            if (state == null)
            {
                SetSellPrice(0);
                SetSellRemainingStock(0);
            }
            else
            {
                var currency = state.GetOfferedItemStacks().FirstOrDefault();
                SetSellPrice(currency?.Quantity ?? 0);

                var item = state.GetRequiredItemStacks().FirstOrDefault();
                if (item != null)
                {
                    SetOffer(item);
                    SetSellRemainingStock(state.RemainingStock);
                }
            }
        }

        private void SetupSellOrder(TradeOrderState state)
        {
            if (state == null)
            {
                SetBuyPrice(0);
                SetBuyRemainingStock(0);
            }
            else
            {
                var currency = state.GetRequiredItemStacks().FirstOrDefault();
                SetBuyPrice(currency?.Quantity ?? 0);

                var item = state.GetOfferedItemStacks().FirstOrDefault();
                if (item != null)
                {
                    SetOffer(item);
                    SetBuyRemainingStock(state.RemainingStock);
                }
            }
        }

        private async void InitialSetup()
        {
            if (Props.buyTradeOrderEntityId != 0)
            {
                if (!TradeOrderState.TryGet(Props.buyTradeOrderEntityId, out var tradeOrder))
                {
                    var results = await SpacetimeService.conn.Db.TradeOrderState.RemoteQuery($"WHERE entity_id = {Props.buyTradeOrderEntityId}");
                    tradeOrder = results.Length > 0 ? results[0] : null;
                }

                SetupBuyOrder(tradeOrder);
            }
            else
            {
                SetupBuyOrder(null);
            }

            if (Props.sellTradeOrderEntityId != 0)
            {
                if (!TradeOrderState.TryGet(Props.sellTradeOrderEntityId, out var tradeOrder))
                {
                    var results = await SpacetimeService.conn.Db.TradeOrderState.RemoteQuery($"WHERE entity_id = {Props.sellTradeOrderEntityId}");
                    tradeOrder = results.Length > 0 ? results[0] : null;
                }

                SetupSellOrder(tradeOrder);
            }
            else
            {
                SetupSellOrder(null);
            }

            if (InventoryState.GetByOwner(Player.LocalEntityId, 0) == null ||
                InventoryState.GetByOwner(Player.LocalEntityId, 2) == null)
            {
                var results = await SpacetimeService.conn.Db.InventoryState.RemoteQuery($"WHERE owner_entity_id = {Player.LocalEntityId}");
                SetupPlayerInventory(results);
            }
            else
            {
                var building = BuildingState.Get(Props.shopEntityId);
                var shopInventories = building != null ? InventoryState.GetNearbyPlayerInventories(Player.Local, building)
                    : InventoryState.GetNearbyPlayerInventories(Player.Local, DeployableStateV2.Get(Props.shopEntityId));

                SetupPlayerInventory(shopInventories.ToArray());
            }

            var inventories = InventoryState.GetAllByOwner(Props.shopEntityId);
            if (inventories == null || !inventories.Any())
            {
                var results = await SpacetimeService.conn.Db.InventoryState.RemoteQuery($"WHERE owner_entity_id = {Props.shopEntityId}");
                inventories = results.Any() ? results.ToList() : null;
            }
            SetupShopInventory(inventories);
        }
    }

    [RishValueType]
    public struct MarketModeShopListingProps
    {
        public ulong shopEntityId;
        public ulong buyTradeOrderEntityId;
        public ulong sellTradeOrderEntityId;
        public bool editable;
        public bool viewOnlyMode;
        public bool isNPCStore;

        [IgnoreComparison]
        public Action<ulong, ulong> editAction;
    }

    [RishValueType]
    public struct MarketModeShopListingState
    {
        public UIItemStack offer;

        public int playerStock;
        public int shopStock;
        public int playerWallet;
        public int buyPrice;
        public int sellPrice;

        public int buyRemainingStock;
        public int sellRemainingStock;

        public bool canBuy => buyRemainingStock > 0;
        public bool canSell => sellRemainingStock > 0;

        public bool loaded => offer.id > 0;
    }
}