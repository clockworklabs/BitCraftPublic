using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public partial class TradeFinderModal
    {
        private class ClaimState
        {
            public event Action OnDirty;

            public ulong EntityId { get; private set; }
            public bool IsRegionalMarketplace => EntityId == 0;

            private HashSet<string> ExpandedCategories { get; } = new(StringComparer.OrdinalIgnoreCase);
            private HashSet<string> CollapsedSearchCategories { get; } = new(StringComparer.OrdinalIgnoreCase);

            public bool IsCategoryExpanded(string category) => IsSearching
                ? !CollapsedSearchCategories.Contains(category)
                : ExpandedCategories.Contains(category);

            public void SetCategoryExpanded(string category, bool expanded)
            {
                var changed = IsSearching
                    ? expanded ? CollapsedSearchCategories.Remove(category) : CollapsedSearchCategories.Add(category)
                    : expanded ? ExpandedCategories.Add(category) : ExpandedCategories.Remove(category);
                if (changed) OnDirty?.Invoke();
            }

            private HashSet<int> ItemsOrders { get; } = new();
            private HashSet<int> CargosOrders { get; } = new();
            public int ListingsCount => ItemsOrders.Count + CargosOrders.Count;
            private List<OrderState> BuyEntries { get; } = new();
            private ReadOnlyCollection<OrderState> _readOnlyBuyEntries;
            private ReadOnlyCollection<OrderState> ReadOnlyBuyEntries => _readOnlyBuyEntries ??= BuyEntries.AsReadOnly();
            private List<OrderState> SellEntries { get; } = new();
            private ReadOnlyCollection<OrderState> _readOnlySellEntries;
            private ReadOnlyCollection<OrderState> ReadOnlySellEntries => _readOnlySellEntries ??= SellEntries.AsReadOnly();

            public string Name { get; private set; }
            public string LowerName { get; private set; }

            public LargeHexTile Location { get; private set; }
            public int DistanceToPlayer { get; private set; }

            private bool? _visible;
            public bool Visible
            {
                get => _visible ?? false;
                private set
                {
                    if (_visible == value) return;

                    _visible = value;
                    OnDirty?.Invoke();

                    SharedState.OnChildDirty();
                }
            }

            private bool IsSearching { get; set; }
            private string LastSearch { get; set; }
            private string LastLocationSearch { get; set; }
            private bool _defaultExpanded;
            private bool DefaultExpanded
            {
                get => _defaultExpanded;
                set
                {
                    if (_defaultExpanded == value) return;
                    _defaultExpanded = value;
                    OnDirty?.Invoke();
                }
            }
            private bool _searchExpanded;
            private bool SearchExpanded
            {
                get => _searchExpanded;
                set
                {
                    if (_searchExpanded == value) return;
                    _searchExpanded = value;
                    OnDirty?.Invoke();
                }
            }
            public bool Expanded => IsSearching ? SearchExpanded : DefaultExpanded;

            public void Create(ClaimEntryData data)
            {
                EntityId = data.entityId;

                foreach (var orderEntityId in data.buyEntries)
                {
                    var order = SharedState.CreateOrder(orderEntityId, this);

                    var orderData = order.Data;
                    if (orderData.isCargo)
                    {
                        CargosOrders.Add(orderData.id);
                    }
                    else
                    {
                        ItemsOrders.Add(orderData.id);
                    }

                    BuyEntries.Add(order);
                }
                foreach (var orderEntityId in data.sellEntries)
                {
                    var order = SharedState.CreateOrder(orderEntityId, this);

                    var orderData = order.Data;
                    if (orderData.isCargo)
                    {
                        CargosOrders.Add(orderData.id);
                    }
                    else
                    {
                        ItemsOrders.Add(orderData.id);
                    }

                    SellEntries.Add(order);
                }

                SpacetimeService.conn.Db.MobileEntityState.OnUpdate += OnMobileEntityUpdate;

                InitialSetup();
            }

            public void Reset()
            {
                SpacetimeService.conn.Db.MobileEntityState.OnUpdate -= OnMobileEntityUpdate;

                foreach (var entry in BuyEntries)
                {
                    entry.Reset();
                }
                foreach (var entry in SellEntries)
                {
                    entry.Reset();
                }
                SharedState.ResetClaim(EntityId);

                EntityId = 0;
                _visible = null;

                ItemsOrders.Clear();
                CargosOrders.Clear();
                ExpandedCategories.Clear();
                CollapsedSearchCategories.Clear();
                IsSearching = false;
                LastSearch = null;
                LastLocationSearch = null;
                _searchExpanded = false;
                BuyEntries.Clear();
                SellEntries.Clear();
                Name = null;
                LowerName = null;
                Location = default;
                DistanceToPlayer = 0;
            }

            public ReadOnlyCollection<OrderState> GetAllBuyOrders() => ReadOnlyBuyEntries;
            public ReadOnlyCollection<OrderState> GetAllSellOrders() => ReadOnlySellEntries;

            private void ReFilter() => SharedState.ReFilter(this);
            public bool Filter(ShopFilterData filter)
            {
                var dirty = false;
                foreach (var shop in BuyEntries)
                {
                    dirty |= shop.Filter(filter);
                }
                foreach (var shop in SellEntries)
                {
                    dirty |= shop.Filter(filter);
                }

                var isSearching = !filter.search.IsEmpty || !filter.locationSearch.IsEmpty;
                if (isSearching != IsSearching ||
                    !string.Equals(LastSearch, filter.search.value, StringComparison.Ordinal) ||
                    !string.Equals(LastLocationSearch, filter.locationSearch.value, StringComparison.Ordinal))
                {
                    IsSearching = isSearching;
                    LastSearch = filter.search.value;
                    LastLocationSearch = filter.locationSearch.value;
                    // A new query reveals every matching result, while keeping browsing expansion separate.
                    _searchExpanded = isSearching;
                    CollapsedSearchCategories.Clear();
                    dirty = true;
                    OnDirty?.Invoke();
                }

                Visible = IsVisible();

                return dirty;
            }

            private bool IsVisible()
            {
                foreach (var shop in BuyEntries)
                {
                    if (shop.Visible) return true;
                }
                foreach (var shop in SellEntries)
                {
                    if (shop.Visible) return true;
                }

                return false;
            }

            private void OnMobileEntityUpdate(EventContext ctx, MobileEntityState oldValue, MobileEntityState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId) return;

                Setup(newValue);
            }

            private void Setup(MobileEntityState state)
            {
                if (IsRegionalMarketplace) return;
                SetDistanceToPlayer(state?.Location.ParentLargeTile.DistanceTo(Location) ?? int.MaxValue);
            }

            private void InitialSetup()
            {
                if (IsRegionalMarketplace)
                {
                    var regionIndex = Player.Local.SmallHexTileCoordinates.Region.ToRegionIndex();
                    var regionName = SpacetimeService.global.Db.WorldRegionNameState.Id.Find(regionIndex)?.PlayerFacingName;
                    Name = string.IsNullOrEmpty(regionName) ? $"Region {{0}}|~{regionIndex}" : $"{{0}} (R{{1}})|~{regionName}|~{regionIndex}";
                }
                else
                {
                    var claimDescription = SharedState.GetClaimState(EntityId);
                    var totemLocation = SharedState.GetLocationState(claimDescription.OwnerBuildingEntityId);

                    Location = totemLocation?.SmallHexTileCoordinates.ParentLargeTile ?? default;
                    Name = claimDescription.CensoredName;
                }
                LowerName = Name.ToLowerInvariant();

                Setup(MobileEntityState.Get(Player.LocalEntityId));

                ReFilter();
                OnDirty?.Invoke();
            }

            private void SetDistanceToPlayer(int value)
            {
                if (DistanceToPlayer == value) return;

                DistanceToPlayer = value;

                OnDirty?.Invoke();
            }

            public void SetExpanded(bool value)
            {
                if (IsSearching)
                {
                    SearchExpanded = value;
                }
                else
                {
                    DefaultExpanded = value;
                }
            }

            public void OnChildVisibility()
            {
                var visible = IsVisible();
                if (Visible == visible) return;
                Visible = visible;
                OnDirty?.Invoke();
            }
        }
    }
}
