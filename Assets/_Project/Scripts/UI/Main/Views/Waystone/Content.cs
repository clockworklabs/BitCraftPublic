using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class WaystoneModal
    {
        public partial class Content : RishElement<ContentProps, ContentState>, IMountingListener
        {

            private SubscriptionHandle regionSubscriptionHandle;
            private BitCraft.Global.SubscriptionHandle globalSubscriptionHandle;

            void IMountingListener.ElementDidMount()
            {
                Refresh();
            }
            void IMountingListener.ElementWillUnmount()
            {
                if (regionSubscriptionHandle != null && regionSubscriptionHandle.IsActive)
                {
                    regionSubscriptionHandle.Unsubscribe();
                }
                regionSubscriptionHandle = null;

                if (globalSubscriptionHandle != null && globalSubscriptionHandle.IsActive)
                {
                    globalSubscriptionHandle.Unsubscribe();
                }
                globalSubscriptionHandle = null;

                SharedState.Reset();
            }

            protected override Element Render() => VStack.Create(
                className: "waystone-content",
                gap: 3,
                children: new Children
                {
                    HStack.Create(
                        gap: 1,
                        children: new Children
                        {
                            Filters.Create(
                                data: State.filter,
                                disabled: State.loading,
                                onChange: SetFilter),
                            EnergyContainer.Create(),
                            EncumbranceContainer.Create(),
                        }),
                    Entries.Create(
                        loading: State.loading,
                        entityId: Props.entityId,
                        onOverlay: OnOverlay),
                    SmallButton.Create(
                        action: Refresh,
                        disabled: State.loading,
                        label: "Refresh Results")
                });

            private void OnOverlay(Element content) => Props.onOverlay?.Invoke(content);

            private void Refresh()
            {
                if (State.loading)
                {
                    return;
                }

                var currentTime = ServerTime.CurrentTime;
                if (currentTime - State.lastRefresh < 10000)
                {
                    return;
                }

                LoadEntries();
            }

            private string[] GetWaystoneSubscriptions() => GetDestinationWaystoneDescriptionIds()
                    .SelectMany(id => new[]
                    {
                        $"SELECT * FROM building_state WHERE building_description_id = {id}",
                        $"SELECT location_state.* FROM location_state JOIN building_state ON building_state.entity_id = location_state.entity_id WHERE building_state.building_description_id = {id}",
                    })
                    .ToArray();

            private static HashSet<int> GetDestinationWaystoneDescriptionIds() => BuildingDesc.Enumerator
                .Where(description => description.HasCategory(BuildingCategory.Waystone))
                .Select(description => description.Id)
                .ToHashSet();

            private void LoadEntries()
            {
                // Note: we cannot use OnInsert because the new subscriptions will only add the buildings that are not already local
                // (off-chunks or off-region). Therefore we need to wait until the subscription is applied to then check all known buildings
                // in order to get both new and previously known buildings.
                SetLoading(true);
                regionSubscriptionHandle = SpacetimeService.conn.SubscriptionBuilder().OnError(OnWaystoneSubscriptionError).OnApplied(OnWaystoneSubscriptionApplied).Subscribe(GetWaystoneSubscriptions());
            }

            private void OnWaystoneSubscriptionApplied(SubscriptionEventContext context)
            {
                if (!IsMounted) { return; }

                var destinationWaystoneDescriptionIds = GetDestinationWaystoneDescriptionIds();
                var claimSubscriptions = new List<string>();
                foreach (var building in SpacetimeService.conn.Db.BuildingState.Iter().Where(b => destinationWaystoneDescriptionIds.Contains(b.BuildingDescriptionId)))
                {
                    var buildingEntityId = building.EntityId;
                    claimSubscriptions.Add($"SELECT * FROM claim_state WHERE entity_id = {building.ClaimEntityId}");
                }
                globalSubscriptionHandle = SpacetimeService.global.SubscriptionBuilder().OnError(OnClaimSubscriptionError).OnApplied(OnClaimSubscriptionApplied).Subscribe(claimSubscriptions.ToArray());
            }

            private void OnClaimSubscriptionApplied(Global.SubscriptionEventContext context)
            {
                if (!IsMounted) { return; }

                var playerTile = MobileEntityState.Get(Player.LocalEntityId).Location.ParentLargeTile;
                var playerRegion = playerTile.Region.ToRegionIndex();

                var allClaims = SpacetimeService.global.Db.ClaimState.Iter().Distinct(ClaimComparer).Where(claim => claim != null && (claim.Neutral || Discovery.AcquiredClaim(claim.EntityId))).ToArray();
                var allClaimsEntityIds = new HashSet<ulong>();
                foreach (var claim in allClaims)
                {
                    allClaimsEntityIds.Add(claim.EntityId);
                }

                var waystoneTiles = new Dictionary<ulong, LargeHexTile>();
                var waystoneInPlayerRegion = new Dictionary<ulong, bool>();
                var waystoneDistances = new Dictionary<ulong, float>();
                var waystoneClaims = new Dictionary<ulong, ulong>();

                var buildingLocations = new Dictionary<ulong, LargeHexTile>();
                var waystoneLocationsList = new List<LocationState>();
                var waystoneEntries = new List<ulong>();
                var destinationWaystoneDescriptionIds = GetDestinationWaystoneDescriptionIds();
                var waystoneBuildings = SpacetimeService.conn.Db.BuildingState.Iter().Where(b => destinationWaystoneDescriptionIds.Contains(b.BuildingDescriptionId));

                foreach (var building in waystoneBuildings)
                {
                    var buildingEntityId = building.EntityId;
                    var location = LocationState.Get(buildingEntityId);
                    waystoneLocationsList.Add(location);
                    buildingLocations[buildingEntityId] = location.SmallHexTileCoordinates.ParentLargeTile;
                    var claimEntityId = building.ClaimEntityId;

                    if (claimEntityId <= 0 || !buildingLocations.TryGetValue(buildingEntityId, out var tile)) continue;

                    waystoneEntries.Add(buildingEntityId);

                    waystoneTiles[buildingEntityId] = tile;
                    waystoneInPlayerRegion[buildingEntityId] = tile.Region.ToRegionIndex() == playerRegion;
                    waystoneDistances[buildingEntityId] = playerTile.DistanceTo(tile);
                    waystoneClaims[buildingEntityId] = claimEntityId;
                }

                waystoneEntries.Sort((a, b) =>
                {
                    var regionA = waystoneInPlayerRegion[a];
                    var regionB = waystoneInPlayerRegion[b];
                    if (regionA != regionB)
                    {
                        return regionB.CompareTo(regionA);
                    }
                    return waystoneDistances[a].CompareTo(waystoneDistances[b]);
                });

                using (ManagedContext.New())
                {
                    var waystones = new RishList<WaystoneEntryData>();
                    foreach (var entityId in waystoneEntries)
                    {
                        var claimEntityId = waystoneClaims[entityId];
                        if (!allClaimsEntityIds.Contains(claimEntityId)) continue;

                        waystones.Add(new WaystoneEntryData { entityId = entityId, tile = waystoneTiles[entityId] });
                    }

                    SetEntries(waystoneBuildings.ToArray(), waystoneLocationsList.ToArray(), allClaims, waystones);
                }
                SetLoading(false);
                SetLastRefresh(ServerTime.CurrentTime);
                regionSubscriptionHandle.Unsubscribe();
                globalSubscriptionHandle.Unsubscribe();
            }

            private void OnClaimSubscriptionError(Global.ErrorContext context, Exception exception)
            {
                if (!IsMounted) { return; }

                Log.Error($"Claim subscription error - {exception}");
                regionSubscriptionHandle.Unsubscribe();
                SetLoading(false);
            }

            private void OnWaystoneSubscriptionError(ErrorContext context, Exception exception)
            {
                if (!IsMounted) { return; }

                Log.Error($"Waystone subscription error - {exception}");
                SetLoading(false);
            }

            private void SetFilter(FilterData filter)
            {
                SharedState.Filter(filter);

                RishSetFilter(filter);
            }

            private void SetEntries(BuildingState[] buildings, LocationState[] locations, Global.ClaimState[] claimDescriptions, RishList<WaystoneEntryData> entries)
            {
                SharedState.Setup(buildings, locations, claimDescriptions, entries, State.filter);

                SetEntries(entries);
            }

            private static ClaimStateComparer _claimComparer;
            private static ClaimStateComparer ClaimComparer => _claimComparer ??= new ClaimStateComparer();
            private class ClaimStateComparer : IEqualityComparer<Global.ClaimState>
            {
                public bool Equals(Global.ClaimState a, Global.ClaimState b)
                {
                    if (ReferenceEquals(a, b)) return true;
                    if (ReferenceEquals(a, null) || ReferenceEquals(b, null)) return false;
                    return a.EntityId == b.EntityId;
                }

                public int GetHashCode(Global.ClaimState state) => state.EntityId.GetHashCode();
            }
        }

        [RishValueType]
        public struct WaystoneEntryData
        {
            public ulong entityId;
            public LargeHexTile tile;
        }

        [RishValueType]
        public struct ContentProps
        {
            public ulong entityId;

            [IgnoreComparison]
            public Action<Element> onOverlay;
        }

        [RishValueType]
        public struct ContentState
        {
            public long lastRefresh;
            public bool loading;
            public FilterData filter;
            public RishList<WaystoneEntryData> entries;
        }
    }
}