using System;
using System.Collections.Generic;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class TradeFinderModal
    {
        public partial class ClaimEntry : RishElement<ClaimEntryProps, ClaimEntryState>, IPropsListener
        {
            private ClaimState ClaimState { get; set; }

            private List<EntityData> EntitiesList { get; } = new();
            private Dictionary<int, List<ulong>> ItemBuyOrders { get; } = new();
            private Dictionary<int, List<ulong>> CargoBuyOrders { get; } = new();
            private Dictionary<int, List<ulong>> ItemSellOrders { get; } = new();
            private Dictionary<int, List<ulong>> CargoSellOrders { get; } = new();
            private List<List<ulong>> OrdersLists { get; } = new();

            void IPropsListener.PropsDidChange()
            {
                ClaimState = SharedState.GetClaim(Props.entityId);
                ClaimState.OnDirty += OnDirty;
                Setup();
            }
            void IPropsListener.PropsWillChange()
            {
                ClaimState.OnDirty -= OnDirty;
            }

            protected override Element Render() => LargeExpandableView.Create(
                name: I18N.DontLocalize(State.name),
                description: ClaimState.IsRegionalMarketplace ? null : $"{{0}} hexes away|~{State.distance}",
                metadata: BadgeLabel.Create(badge: BasicIcons.Tag, label: $"{{0}} Listings|~{State.listingsCount}"),
                buttons: ClaimState.IsRegionalMarketplace
                    ? Element.Null
                    : SmallButton.Create(action: Sappy.ShowOnMap, icon: BasicIcons.Pin, type: SmallButton.Type.Secondary),
                expanded: State.expanded,
                onExpanded: ClaimState.SetExpanded,
                content: VStack.Create(
                    gap: 2,
                    children: new Children
                    {
                        Sticky.Create(content: Div.Create(
                            className: new ClassName
                            {
                                "themed",
                                "bg-paper"
                            },
                            children: HStack.Create(
                                className: new ClassName
                                {
                                    "themed",
                                    "text-sand",
                                    "bg-white--10",
                                    "pl-1",
                                    "pr-2"
                                },
                                gap: 3,
                                children: new Children
                                {
                                    Div.Create(className: "flex-grow-1"),
                                    H6.Create(className: "trade-finder-count-column", text: "Buy Orders"),
                                    H6.Create(className: "trade-finder-price-column", text: "Buy Price"),
                                    H6.Create(className: "trade-finder-count-column", text: "Sell Orders"),
                                    H6.Create(className: "trade-finder-price-column", text: "Sell Price"),
                                }))),
                        VStack.Create(gap: 1, children: State.children)
                    }));

            [SapTarget]
            private void ShowOnMap()
            {
                if (!ClaimState.IsRegionalMarketplace) CameraController.Instance.GoToMap(ClaimState.Location.CenterTile);
            }

            private void Setup()
            {
                SetName(ClaimState.Name);

                OnDirty();
            }

            private void OnDirty()
            {
                SetExpanded(ClaimState.Expanded);
                SetDistance(ClaimState.DistanceToPlayer);
                SetListingsCount(ClaimState.ListingsCount);

                if (!ClaimState.Expanded)
                {
                    SetChildren(Children.Null);
                    return;
                }

                var ordersIndex = 0;

                EntitiesList.Clear();
                ItemBuyOrders.Clear();
                CargoBuyOrders.Clear();
                foreach (var entry in ClaimState.GetAllBuyOrders())
                {
                    if (!entry.Visible) continue;
                    var entityId = entry.EntityId;
                    var data = entry.Data;
                    var dictionary = data.isCargo ? CargoBuyOrders : ItemBuyOrders;
                    if (!dictionary.TryGetValue(data.id, out var orders))
                    {
                        if (ordersIndex >= OrdersLists.Count)
                        {
                            orders = new List<ulong>();
                            OrdersLists.Add(orders);
                        }
                        else
                        {
                            orders = OrdersLists[ordersIndex];
                            orders.Clear();
                        }
                        ordersIndex++;

                        dictionary.Add(data.id, orders);
                        EntitiesList.Add(data);
                    }
                    orders.Add(entityId);
                }
                ItemSellOrders.Clear();
                CargoSellOrders.Clear();
                foreach (var entry in ClaimState.GetAllSellOrders())
                {
                    if (!entry.Visible) continue;
                    var entityId = entry.EntityId;
                    var data = entry.Data;
                    var dictionary = data.isCargo ? CargoSellOrders : ItemSellOrders;
                    if (!dictionary.TryGetValue(data.id, out var orders))
                    {
                        if (ordersIndex >= OrdersLists.Count)
                        {
                            orders = new List<ulong>();
                            OrdersLists.Add(orders);
                        }
                        else
                        {
                            orders = OrdersLists[ordersIndex];
                            orders.Clear();
                        }
                        ordersIndex++;

                        dictionary.Add(data.id, orders);

                        var buyDictionary = data.isCargo ? CargoBuyOrders : ItemBuyOrders;
                        if (!buyDictionary.ContainsKey(data.id))
                        {
                            EntitiesList.Add(data);
                        }
                    }
                    orders.Add(entityId);
                }

                EntitiesList.Sort((a, b) =>
                {
                    var tierComparison = a.GetTier().v.CompareTo(b.GetTier().v);
                    if (tierComparison != 0) return tierComparison;

                    var typeComparison = a.isCargo.CompareTo(b.isCargo);
                    if (typeComparison != 0) return typeComparison;

                    return string.CompareOrdinal(a.GetName(), b.GetName());
                });

                using (ManagedContext.New())
                {
                    var children = new Children();
                    if (ClaimState.IsRegionalMarketplace)
                    {
                        var categories = new SortedDictionary<string, List<EntityData>>(StringComparer.OrdinalIgnoreCase);
                        foreach (var data in EntitiesList)
                        {
                            var tag = data.isCargo ? CargoDesc.Get(data.id)?.Tag : ItemDesc.Get(data.id)?.Tag;
                            var slashIndex = tag?.IndexOf('/') ?? -1;
                            var category = slashIndex < 0 ? tag : tag[..slashIndex];
                            category = string.IsNullOrWhiteSpace(category)
                                ? "Other"
                                : MarketplaceBuyTab.Tag.TopLevel.Get(category)?.Name ?? category;
                            if (!categories.TryGetValue(category, out var entries))
                            {
                                entries = new List<EntityData>();
                                categories.Add(category, entries);
                            }
                            entries.Add(data);
                        }

                        foreach (var category in categories)
                        {
                            var name = category.Key;
                            var expanded = ClaimState.IsCategoryExpanded(name);
                            // Do not create item elements for collapsed categories.
                            children.Add(SmallExpandableView.Create(
                                key: (ulong)children.Count,
                                name: I18N.DontLocalize(name),
                                metadata: BadgeLabel.Create(badge: BasicIcons.Tag, label: $"{{0}} Listings|~{category.Value.Count}"),
                                expanded: expanded,
                                onExpanded: value => ClaimState.SetCategoryExpanded(name, value),
                                children: expanded ? CreateListings(category.Value) : Children.Null));
                        }
                    }
                    else
                    {
                        children = CreateListings(EntitiesList);
                    }

                    SetChildren(children);
                }
            }

            [RequiresManagedContext]
            private Children CreateListings(List<EntityData> entries)
            {
                var children = new Children();
                foreach (var data in entries)
                {
                    var buyOrders = data.isCargo ? CargoBuyOrders : ItemBuyOrders;
                    var sellOrders = data.isCargo ? CargoSellOrders : ItemSellOrders;
                    buyOrders.TryGetValue(data.id, out var buy);
                    sellOrders.TryGetValue(data.id, out var sell);
                    children.Add(ListingEntry.Create(
                        key: ((ulong)(uint)data.id << 1) | (data.isCargo ? 1UL : 0UL),
                        data: data,
                        buyOrders: buy,
                        sellOrders: sell));
                }
                return children;
            }
        }

        [RishValueType]
        public struct ClaimEntryProps
        {
            public ulong entityId;
        }

        [RishValueType]
        public struct ClaimEntryState
        {
            public RishString name;
            public int distance;
            public Children children;
            public bool expanded;
            public int listingsCount;
        }
    }
}
