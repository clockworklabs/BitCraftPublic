using System;
using System.Collections.Generic;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class MarketplaceBuyTab
    {
        public partial class Listings : RishElement<ListingsProps, ListingsState>, IMountingListener, IPropsListener<ListingsProps>
        {
            private static Dictionary<int, int> ItemsOrders { get; } = new();
            private static Dictionary<int, int> CargosOrders { get; } = new();
            private HashSet<string> ExpandedCategories { get; } = new(StringComparer.OrdinalIgnoreCase);
            private HashSet<string> CollapsedSearchCategories { get; } = new(StringComparer.OrdinalIgnoreCase);

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.SellOrderState.OnInsert += OnSellOrderInsert;
                SpacetimeService.conn.Db.SellOrderState.OnDelete += OnSellOrderDelete;
                SpacetimeService.conn.Db.SellOrderState.OnUpdate += OnSellOrderUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.SellOrderState.OnInsert -= OnSellOrderInsert;
                SpacetimeService.conn.Db.SellOrderState.OnDelete -= OnSellOrderDelete;
                SpacetimeService.conn.Db.SellOrderState.OnUpdate -= OnSellOrderUpdate;

                ItemsOrders.Clear();
                CargosOrders.Clear();
            }

            void IPropsListener<ListingsProps>.PropsDidChange(ListingsProps? prev)
            {
                if (!prev.HasValue || prev.Value.claimEntityId != Props.claimEntityId)
                {
                    ExpandedCategories.Clear();
                    CollapsedSearchCategories.Clear();
                    Setup(SpacetimeService.conn.Db.SellOrderState.Iter());
                }
                else if (!RishUtils.Compare(prev.Value.tagFilter, Props.tagFilter) || !RishUtils.SmartCompare(prev.Value.searchData, Props.searchData))
                {
                    if (!RishUtils.Compare(prev.Value.searchData.search, Props.searchData.search))
                    {
                        CollapsedSearchCategories.Clear();
                    }
                    SetupChildren();
                }
            }
            void IPropsListener<ListingsProps>.PropsWillChange() { }

            protected override Element Render() => MarketplaceModal.ListingsTable.Create(
                className: "flex-grow-1",
                tab: MarketplaceModal.Tabs.Buy,
                grouped: true,
                children: State.children);

            private void Setup(IEnumerable<AuctionListingState> orders)
            {
                ItemsOrders.Clear();
                CargosOrders.Clear();
                foreach (var order in orders)
                {
                    AddOrder((ItemType)order.ItemType, order.ItemId, false);
                }

                SetupChildren();
            }

            private void SetupChildren()
            {
                using (ManagedContext.New())
                {
                    var children = new Children();
                    var searchData = Props.searchData;
                    var categories = new SortedDictionary<string, List<MarketplaceModal.ItemDescription>>(StringComparer.OrdinalIgnoreCase);
                    foreach (var description in MarketplaceModal.Descriptions)
                    {
                        if (searchData.tier > 0 && description.tier != searchData.tier) continue;
                        if ((!searchData.showUnavailable ?? !searchData.defaultShowValue) ||
                            !MarketplaceModal.CanCreateListing(description.type, description.id))
                        {
                            switch (description.type)
                            {
                                case ItemType.Item:
                                    if (!ItemsOrders.ContainsKey(description.id)) continue;
                                    break;
                                case ItemType.Cargo:
                                    if (!CargosOrders.ContainsKey(description.id)) continue;
                                    break;
                                default:
                                    throw new ArgumentOutOfRangeException();
                            }
                        }

                        var sourceName = description.type == ItemType.Item
                            ? ItemDesc.Get(description.id)?.Name
                            : CargoDesc.Get(description.id)?.Name;
                        var tag = description.tag.value;
                        var categoryPath = string.IsNullOrWhiteSpace(tag)
                            ? "Other"
                            : Tag.TopLevel.Get(tag)?.WholeTag ?? tag;
                        if (!LocalizedSearch.Matches(sourceName, searchData.search) &&
                            !LocalizedSearch.Matches(categoryPath, searchData.search)) continue;
                        if (!Props.tagFilter.IsEmpty)
                        {
                            var lowerTag = Props.tagFilter.ToLowerInvariant();
                            var tagLength = Props.tagFilter.Length;
                            if (!tag.StartsWith(lowerTag, StringComparison.Ordinal) ||
                                (tag.Length > tagLength && tag[tagLength] != '/')) continue;
                        }
                        var slashIndex = tag?.IndexOf('/') ?? -1;
                        var category = slashIndex < 0 ? tag : tag[..slashIndex];
                        category = string.IsNullOrWhiteSpace(category)
                            ? "Other"
                            : Tag.TopLevel.Get(category)?.Name ?? category;
                        if (!categories.TryGetValue(category, out var entries))
                        {
                            entries = new List<MarketplaceModal.ItemDescription>();
                            categories.Add(category, entries);
                        }
                        entries.Add(description);
                    }

                    foreach (var category in categories)
                    {
                        var name = category.Key;
                        var expanded = searchData.search.IsEmpty
                            ? ExpandedCategories.Contains(name)
                            : !CollapsedSearchCategories.Contains(name);
                        var listings = new Children();
                        if (expanded)
                        {
                            foreach (var description in category.Value)
                            {
                                listings.Add(Listing.Create(
                                    key: ((ulong)(uint)description.id << 1) | (description.type == ItemType.Cargo ? 1UL : 0UL),
                                    claimEntityId: Props.claimEntityId,
                                    itemId: description.id,
                                    itemType: description.type,
                                    action: Inspect));
                            }
                        }
                        children.Add(SmallExpandableView.Create(
                            key: (ulong)children.Count,
                            name: name,
                            metadata: BadgeLabel.Create(badge: BasicIcons.Tag, label: $"{{0}} Listings|~{category.Value.Count}"),
                            expanded: expanded,
                            onExpanded: value => SetCategoryExpanded(name, value),
                            children: VStack.Create(gap: 1, children: listings)));
                    }

                    SetChildren(children);
                }
            }

            private void SetCategoryExpanded(string category, bool expanded)
            {
                if (Props.searchData.search.IsEmpty)
                {
                    if (expanded) ExpandedCategories.Add(category);
                    else ExpandedCategories.Remove(category);
                }
                else
                {
                    if (expanded) CollapsedSearchCategories.Remove(category);
                    else CollapsedSearchCategories.Add(category);
                }
                SetupChildren();
            }

            private void Inspect(ItemType itemType, int itemId)
            {
                using (ManagedContext.New())
                {
                    Inspect(Inspection.Create(
                        buildingEntityId: Props.buildingEntityId,
                        claimEntityId: Props.claimEntityId,
                        itemType: itemType,
                        itemId: itemId,
                        goBackAction: ClearInspection));
                }
            }
            private void ClearInspection() => Inspect(Element.Null);
            private void Inspect(Element element) => Props.onInspection?.Invoke(element);

            private void OnSellOrderInsert(EventContext ctx, AuctionListingState newValue)
            {
                AddOrder((ItemType)newValue.ItemType, newValue.ItemId);
            }
            private void OnSellOrderDelete(EventContext ctx, AuctionListingState oldValue)
            {
                RemoveOrder((ItemType)oldValue.ItemType, oldValue.ItemId);
            }
            private void OnSellOrderUpdate(EventContext ctx, AuctionListingState oldValue, AuctionListingState newValue)
            {
                if (newValue.ItemType == oldValue.ItemType && newValue.ItemId == oldValue.ItemId) return;

                RemoveOrder((ItemType)oldValue.ItemType, oldValue.ItemId, false);
                AddOrder((ItemType)newValue.ItemType, newValue.ItemId, false);

                SetupChildren();
            }

            private void AddOrder(ItemType type, int id, bool setupChildren = true)
            {
                var dirty = false;
                switch (type)
                {
                    case ItemType.Item:
                        if (!ItemsOrders.TryGetValue(id, out var currentItemCount))
                        {
                            ItemsOrders.Add(id, 1);
                            dirty = true;
                        }
                        else
                        {
                            ItemsOrders[id] = currentItemCount + 1;
                        }
                        break;
                    case ItemType.Cargo:
                        if (!CargosOrders.TryGetValue(id, out var currentCargoCount))
                        {
                            CargosOrders.Add(id, 1);
                            dirty = true;
                        }
                        else
                        {
                            CargosOrders[id] = currentCargoCount + 1;
                        }
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(type), type, null);
                }

                if (dirty && setupChildren)
                {
                    SetupChildren();
                }
            }
            private void RemoveOrder(ItemType type, int id, bool setupChildren = true)
            {
                var dirty = false;
                switch (type)
                {
                    case ItemType.Item:
                        if (ItemsOrders.TryGetValue(id, out var currentItemCount))
                        {
                            if (currentItemCount <= 1)
                            {
                                ItemsOrders.Remove(id);
                                dirty = true;
                            }
                            else
                            {
                                ItemsOrders[id] = currentItemCount - 1;
                            }
                        }
                        break;
                    case ItemType.Cargo:
                        if (CargosOrders.TryGetValue(id, out var currentCargoCount))
                        {
                            if (currentCargoCount <= 1)
                            {
                                CargosOrders.Remove(id);
                                dirty = true;
                            }
                            else
                            {
                                CargosOrders[id] = currentCargoCount - 1;
                            }
                        }
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(type), type, null);
                }

                if (dirty && setupChildren)
                {
                    SetupChildren();
                }
            }
        }

        [RishValueType]
        public struct ListingsProps
        {
            public ulong buildingEntityId;
            public ulong claimEntityId;
            public MarketplaceModal.SearchData searchData;
            public RishString tagFilter;

            [IgnoreComparison]
            public Action<Element> onInspection;
        }

        [RishValueType]
        public struct ListingsState
        {
            public Children children;
        }
    }
}