using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class ShopModal
    {
        public partial class Listings : RishElement<ListingsProps, ListingsState>, IMountingListener, IPropsListener<ListingsProps>
        {
            private const int MarketModeCurrencyId = 1; //Hex coins

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdated;
                SpacetimeService.conn.Db.TradeOrderState.OnUpdate += OnTradeOrderUpdate;
                SpacetimeService.conn.Db.TradeOrderState.OnDelete += OnTradeOrderInsertOrDelete;
                SpacetimeService.conn.Db.TradeOrderState.OnInsert += OnTradeOrderInsertOrDelete;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdated;
                SpacetimeService.conn.Db.TradeOrderState.OnUpdate -= OnTradeOrderUpdate;
                SpacetimeService.conn.Db.TradeOrderState.OnDelete -= OnTradeOrderInsertOrDelete;
                SpacetimeService.conn.Db.TradeOrderState.OnInsert -= OnTradeOrderInsertOrDelete;
            }

            void IPropsListener<ListingsProps>.PropsDidChange(ListingsProps? prev)
            {
                if (!prev.HasValue || prev.Value.shopEntityId != Props.shopEntityId)
                {
                    SetMaxListings(ShopModalCommon.GetMaxListings(Props.shopEntityId));
                }

                if (!prev.HasValue && Props.isOwner)
                {
                    SetFilter(new ShopFilterData
                    {
                        showOutOfStock = true
                    });
                }

                if (Props.isTravelerShop)
                {
                    SpacetimeService.conn.Db.KnowledgeAchievementState.OnUpdate += OnKnowledgeAchievementUpdate;
                    SpacetimeService.conn.Db.ExperienceState.OnUpdate += OnExperienceUpdate;
                    SpacetimeService.conn.Db.TravelerTradeOrderDesc.OnUpdate += TravelerTradeOrderDesc_OnUpdate;
                }

                UpdateListings();
            }

            void IPropsListener<ListingsProps>.PropsWillChange()
            {
                if (Props.isTravelerShop)
                {
                    SpacetimeService.conn.Db.KnowledgeAchievementState.OnUpdate -= OnKnowledgeAchievementUpdate;
                    SpacetimeService.conn.Db.ExperienceState.OnUpdate -= OnExperienceUpdate;
                    SpacetimeService.conn.Db.TravelerTradeOrderDesc.OnUpdate -= TravelerTradeOrderDesc_OnUpdate;
                }
            }

            protected override Element Render()
            {
                var listingsCount = State.listings.Count;
                var maxListings = Mathf.Max(listingsCount, State.maxListings);

                var listings = VStack.Create(
                    className: "flex-grow-1",
                    gap: 1,
                    children: new Children
                    {
                        //heading
                        HStack.Create(
                            gap: 3,
                            className: new ClassName
                            {
                                "px-2",
                                "themed",
                                "text-gold",
                                "dm-text-cloud"
                            },
                            children: new Children
                            {
                                H5.Create(
                                    text: $"Offers ({{0}}/{{1}})|~{listingsCount}|~{maxListings}",
                                    className: new ClassName { "listings-title", "flex-grow-1", "text-middle-left" }),
                                H5.Create(
                                    text: "Stock",
                                    className: new ClassName { "text-nowrap", "text-middle-left", "listing-stock" }),
                                H5.Create(
                                    text: "Request",
                                    className: new ClassName
                                    {
                                        "text-middle-right",
                                        "listing-asking-price"
                                    })
                            }),
                        //listings
                        VScrollView.Create(
                            gap: 1,
                            className: "flex-grow-1",
                            children: State.listings),
                        Props.isOwner
                            ? new Children
                            {
                                // HStack.Create(
                                //     className: "align-items-center",
                                //     gap: 2,
                                //     children: new Children
                                //     {
                                //         H6.Create(text: "Market Mode"),
                                //         FlexibleRTL.Create(className: "flex-grow-1"),
                                //         Toggle.Create(
                                //             on: Props.marketModeEnabled,
                                //             action: OnMarketModeToggled)
                                //     }),
                                SmallButton.Create(
                                    label: "Add New Listing",
                                    disabled: State.listings.Count >= maxListings,
                                    action: AddNewListing)
                            }
                            : Element.Null
                    });

                return VStack.Create(
                    className: "listings",
                    gap: 3,
                    children: new Children
                    {
                        ShopFilters.Create(data: State.filter, onChange: SetFilter),
                        listings
                    });
            }

            private void UpdateListings()
            {
                using (ManagedContext.New())
                {
                    var listings = new Children();
                    if (Props.marketModeEnabled)
                    {
                        UpdateMarketListings(ref listings);
                    }
                    else
                    {
                        UpdateBarterListings(ref listings);
                    }

                    SetListings(listings);
                }
            }

            [RequiresManagedContext]
            private void UpdateBarterListings(ref Children listings)
            {
                var orders = ShopModalCommon.GetDisplayedTradeOrders(Props.shopEntityId, Props.isTravelerShop);

                //order orders based on if player can afford
                if (!Props.isOwner)
                {
                    orders = orders.OrderByDescending(a => ShopModalCommon.GetNumOrdersPlayerCanAfford(a, Props.treasury) > 0);
                }

                var filter = State.filter;

                var inventories = filter.showOutOfStock ? null : InventoryState.GetAllByOwner(Props.shopEntityId);

                //get the listings
                if (!filter.marketOnly)
                {
                    foreach (var tradeOrder in orders)
                    {
                        if (!filter.showOutOfStock)
                        {
                            var stock = Props.isTravelerShop
                                ? tradeOrder.RemainingStock
                                : TradeOrderState.GetBarterAvailableStock(tradeOrder, inventories, Props.treasury);

                            if (stock <= 0) continue;
                        }

                        if (filter.tier > 0 || !filter.type.IsAll || !filter.search.IsEmpty)
                        {
                            var offered = tradeOrder.GetOfferedItemStacks();
                            var required = tradeOrder.GetRequiredItemStacks();

                            var filtered = offered.All(stack => IsFiltered(stack, filter)) && required.All(stack => IsFiltered(stack, filter));
                            if (filtered) continue;
                        }

                        listings.Add(BarterShopListing.Create(
                            key: tradeOrder.EntityId,
                            shopEntityId: Props.shopEntityId,
                            treasury: Props.treasury,
                            editable: Props.isOwner,
                            entityId: tradeOrder.EntityId,
                            clickAction: Props.onListingClick));
                    }
                }
            }

            [RequiresManagedContext]
            private void UpdateMarketListings(ref Children listings)
            {
                var marketModeOrders = new HashSet<KeyValuePair<ulong, ulong>>();
                var orders = ShopModalCommon.GetDisplayedTradeOrders(Props.shopEntityId, Props.isTravelerShop).ToArray();

                var filter = State.filter;
                foreach (var tradeOrder in orders)
                {
                    if (filter.tier > 0 || !filter.type.IsAll || !filter.search.IsEmpty)
                    {
                        var offered = tradeOrder.GetOfferedItemStacks();
                        var required = tradeOrder.GetRequiredItemStacks();

                        var filtered = offered.All(stack => IsFiltered(stack, filter)) && required.All(stack => IsFiltered(stack, filter));
                        if (filtered) continue;
                    }

                    var offeredItemStack = tradeOrder.GetOfferedItemStacks().FirstOrDefault();
                    var requiredItemStack = tradeOrder.GetRequiredItemStacks().FirstOrDefault();

                    if (offeredItemStack == null || requiredItemStack == null)
                    {
                        continue;
                    }

                    if (offeredItemStack.ItemType == ItemType.Item && offeredItemStack.ItemId == MarketModeCurrencyId)
                    {
                        var sellTradeOrder = orders.FirstOrDefault(x => x.GetOfferedItemStacks().Any(y =>
                            y.ItemType == requiredItemStack.ItemType && y.ItemId == requiredItemStack.ItemId));

                        marketModeOrders.Add(new KeyValuePair<ulong, ulong>(tradeOrder.EntityId, sellTradeOrder?.EntityId ?? 0));
                    }
                    else if (requiredItemStack.ItemType == ItemType.Item &&
                             requiredItemStack.ItemId == MarketModeCurrencyId)
                    {
                        var buyTradeOrder = orders.FirstOrDefault(x => x.GetRequiredItemStacks().Any(y =>
                            y.ItemType == offeredItemStack.ItemType && y.ItemId == offeredItemStack.ItemId));

                        marketModeOrders.Add(new KeyValuePair<ulong, ulong>(buyTradeOrder?.EntityId ?? 0,
                            tradeOrder.EntityId));
                    }
                }

                foreach (var marketModeOrder in marketModeOrders)
                {
                    listings.Add(MarketShopListing.Create(
                        key: marketModeOrder.Key > 0
                            ? marketModeOrder.Key
                            : marketModeOrder.Value,
                        shopEntityId: Props.shopEntityId,
                        isNPCStore: Props.isTravelerShop,
                        buyTradeOrderEntityId: marketModeOrder.Key,
                        sellTradeOrderEntityId: marketModeOrder.Value,
                        editable: Props.isOwner,
                        editAction: Props.onMarketModeListingClick));
                }
            }

            private static bool IsFiltered(ItemStack stack, ShopFilterData filter)
            {
                if (filter.tier > 0)
                {
                    var tier = stack.ItemType == ItemType.Item
                        ? stack.Item.Tier
                        : stack.Cargo.Tier;

                    if (tier != filter.tier)
                    {
                        return true;
                    }
                }

                if (!filter.type.IsAll)
                {
                    if (filter.type.IsCargo && stack.ItemType != ItemType.Cargo)
                    {
                        return true;
                    }

                    if (stack.ItemType == ItemType.Cargo) return true;

                    if (filter.type.IsFood && !FoodDesc.TryGet(stack.ItemId, out _))
                    {
                        return true;
                    }

                    if (filter.type.IsEquipment)
                    {
                        var filterSlot = filter.type.GetEquipmentSlot();

                        if (EquipmentDesc.TryGet(stack.ItemId, out var equipment))
                        {
                            var found = false;
                            foreach (var slot in equipment.Slots)
                            {
                                if (slot == filterSlot)
                                {
                                    found = true;
                                    break;
                                }
                            }

                            if (!found)
                            {
                                return true;
                            }
                        }
                        else
                        {
                            return true;
                        }
                    }
                }

                if (!filter.search.IsEmpty)
                {
                    var name = stack.ItemType == ItemType.Item
                        ? stack.Item.Name
                        : stack.Cargo.Name;

                    return !LocalizedSearch.Matches(name, filter.search);
                }

                return false;
            }

            private void AddNewListing()
            {
                Props.onAddNewListing.Invoke();
            }

            private void OnTradeOrderUpdate(EventContext dbEvent, TradeOrderState oldValue, TradeOrderState newValue)
            {
                if (newValue.ShopEntityId != Props.shopEntityId) return;

                UpdateListings();
            }
            private void OnTradeOrderInsertOrDelete(EventContext dbEvent, TradeOrderState value)
            {
                if (value.ShopEntityId != Props.shopEntityId) return;

                UpdateListings();
            }

            private void OnInventoryUpdated(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
            {
                // What if it's shop inventory?
                if (newValue.OwnerEntityId != Player.LocalEntityId && SpacetimeService.conn.Db.DeployableStateV2.OwnerId.Filter(Player.LocalEntityId).All(x => x.EntityId != newValue.OwnerEntityId)) return;

                UpdateListings();
            }

            private void OnExperienceUpdate(EventContext dbEvent, ExperienceState oldValue, ExperienceState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId) return;

                UpdateListings();
            }

            private void TravelerTradeOrderDesc_OnUpdate(EventContext context, TravelerTradeOrderDesc oldRow, TravelerTradeOrderDesc newRow)
            {
                UpdateListings();
            }

            private void OnKnowledgeAchievementUpdate(EventContext dbEvent, KnowledgeAchievementState oldValue, KnowledgeAchievementState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId) return;

                UpdateListings();
            }

            private void OnMarketModeToggled(bool newValue)
            {
                if (!newValue)
                {
                    CloseOverlay();
                    RequestManager.Shared.BarterStallSetMarketModeEnabled(Props.shopEntityId, false);
                    return;
                }

                using (ManagedContext.New())
                {
                    Props.overlayChangedAction?.Invoke(new ModalOverlay
                    {
                        border = RTLDetails.Balanced(),
                        content = SimpleConfirmationOverlay.Create(
                            className: "shop-overlay",
                            title: "Enable Market Mode",
                            text:
                            "Are you sure you want to enable market mode? Any listings without hex coins will be removed.",
                            confirmAction: OnEnableMarketModeConfirmed,
                            cancelAction: CloseOverlay)
                    });
                }
            }

            private void OnEnableMarketModeConfirmed()
            {
                CloseOverlay();
                RequestManager.Shared.BarterStallSetMarketModeEnabled(Props.shopEntityId, true);
            }

            private void CloseOverlay() => Props.overlayChangedAction?.Invoke(Element.Null);

            private void SetFilter(ShopFilterData value)
            {
                RishSetFilter(value);

                UpdateListings();
            }
        }

        [RishValueType]
        public struct ListingsProps
        {
            public ulong shopEntityId;
            public bool isOwner;
            public uint treasury;
            public bool marketModeEnabled;
            public bool isTravelerShop;

            [IgnoreComparison]
            public Action<ulong> onListingClick;
            [IgnoreComparison]
            public Action<ulong, ulong> onMarketModeListingClick;
            [IgnoreComparison]
            public Action onAddNewListing;
            [IgnoreComparison]
            public Action<ModalOverlay> overlayChangedAction;
        }

        [RishValueType]
        public struct ListingsState
        {
            public Children listings;
            public int maxListings;
            public ulong selectedOrderId;
            public ShopFilterData filter;
        }
    }
}