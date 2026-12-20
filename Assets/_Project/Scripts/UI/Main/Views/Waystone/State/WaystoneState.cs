using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class WaystoneModal
    {

        private class WaystoneState
        {
            public event Action OnDirty;

            public ulong EntityId { get; private set; }

            public byte RegionIndex { get; private set; }

            public string RegionName { get; private set; }
            private string RegionLowerName { get; set; }

            public string ClaimName { get; private set; }
            private string ClaimLowerName { get; set; }

            public LargeHexTile Location { get; private set; }
            private LargeHexTile PlayerLocation { get; set; }
            public int DistanceToPlayer { get; private set; }
            public float DistanceCost { get; private set; }

            public float PlayerInventoryProportion { get; private set; }
            private float InventoryMultiplier { get; set; }
            public float InventoryCost => PlayerLocation.Region == Location.Region ? 1f : InventoryMultiplier;

            public int TeleportCost => Mathf.CeilToInt(DistanceCost * InventoryCost);

            private bool _visible;
            public bool Visible
            {
                get => _visible;
                private set
                {
                    if (_visible == value) return;

                    _visible = value;
                    OnDirty?.Invoke();
                }
            }

            public void Create(WaystoneEntryData data)
            {
                EntityId = data.entityId;
                Location = data.tile;

                SpacetimeService.conn.Db.MobileEntityState.OnUpdate += OnMobileEntityUpdate;
                SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdate;

                InitialSetup();
            }

            public void Reset()
            {
                RegionIndex = 0;
                RegionName = null;
                RegionLowerName = null;
                ClaimName = null;
                ClaimLowerName = null;
                Visible = false;
                DistanceToPlayer = 0;
                DistanceCost = 0;
                PlayerInventoryProportion = 0;
                InventoryMultiplier = 0;
                PlayerLocation = default;

                SharedState.ResetWaystone(EntityId);
                EntityId = 0;

                SpacetimeService.conn.Db.MobileEntityState.OnUpdate -= OnMobileEntityUpdate;
                SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdate;
            }

            public bool Filter(FilterData filter)
            {
                var searchFilter = filter.search.ToLowerInvariant();

                var filtered =
                    !string.IsNullOrWhiteSpace(searchFilter) &&
                    !RegionLowerName.Contains(searchFilter) &&
                    !ClaimLowerName.Contains(searchFilter);

                var dirty = Visible == filtered;

                Visible = !filtered;

                return dirty;
            }

            private void OnMobileEntityUpdate(EventContext dbEvent, MobileEntityState oldValue, MobileEntityState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId) return;

                Setup(newValue);
            }

            private void OnInventoryUpdate(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
            {
                if (newValue.OwnerEntityId != Player.LocalEntityId || newValue.InventoryIndex != Player.MainInventoryIndex) return;

                Setup(newValue);
            }

            private void Setup(MobileEntityState state)
            {
                var playerLocation = state?.Location.ParentLargeTile ?? default;
                var regionChanged = PlayerLocation.Region != playerLocation.Region;
                PlayerLocation = playerLocation;

                var distance = state?.Location.ParentLargeTile.DistanceTo(Location) ?? int.MaxValue;
                SetDistanceToPlayer(distance);

                var parameters = SpacetimeService.conn.Db.ParametersDesc.Version.Find(0);
                var baseTeleportCost = parameters.TeleportationBaseEnergyCost;
                var costPerLargeTile = parameters.TeleportationCostPerLargeTile;

                var cost = baseTeleportCost + distance * costPerLargeTile;

                if (Mathf.Approximately(DistanceCost, cost) && !regionChanged) return;
                DistanceCost = cost;
                OnDirty?.Invoke();
            }
            private void Setup(InventoryState state)
            {
                if (state == null)
                {
                    PlayerInventoryProportion = 0;
                }
                else
                {

                    var allPockets = state.Pockets;
                    var filledPocketsCount = allPockets.Count(p => p.Contents != null && p.Contents.Quantity > 0);
                    PlayerInventoryProportion = (float)filledPocketsCount / allPockets.Count;
                }

                var parameters = SpacetimeService.conn.Db.ParametersDesc.Version.Find(0);
                var fullMultiplier = parameters.TeleportationFullInventoryMultiplier;

                var cost = 1f + PlayerInventoryProportion * (fullMultiplier - 1f);

                InventoryMultiplier = cost;
                OnDirty?.Invoke();
            }

            private void SetDistanceToPlayer(int value)
            {
                if (DistanceToPlayer == value) return;
                DistanceToPlayer = value;
                OnDirty?.Invoke();
            }

            private void InitialSetup()
            {
                var building = SharedState.GetBuildingState(EntityId);
                var claim = SharedState.GetClaimState(building.ClaimEntityId);
                var location = SharedState.GetLocationState(EntityId);
                var largeHexTile = location?.SmallHexTileCoordinates.ParentLargeTile;

                RegionIndex = largeHexTile?.Region.ToRegionIndex() ?? 0;
                RegionName = SpacetimeService.global.Db.WorldRegionNameState.Id.Find(RegionIndex)?.PlayerFacingName;
                if (string.IsNullOrEmpty(RegionName))
                {
                    RegionName = $"Region {{0}}|~{RegionIndex}";
                }
                RegionLowerName = RegionName?.ToLowerInvariant();

                var claimName = claim?.Name;
                ClaimName = UserPrefs.ProfanityFilter ? ProfanityFilter.Censor(claimName) : claimName;
                ClaimLowerName = ClaimName?.ToLowerInvariant();

                Location = largeHexTile ?? default;

                Setup(MobileEntityState.Get(Player.LocalEntityId));
                Setup(InventoryState.GetByOwner(Player.LocalEntityId, Player.MainInventoryIndex));
            }
        }
    }
}