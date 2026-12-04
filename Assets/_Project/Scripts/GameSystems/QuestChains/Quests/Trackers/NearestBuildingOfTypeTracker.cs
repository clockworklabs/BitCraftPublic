using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class NearestBuildingOfTypeTracker : OnboardingQuestTracker
    {
        [SerializeField, Required]
        private BuildingType buildingType;

        [SerializeField, InfoBox("When this is enabled, if the player doesn't have the target building in their " +
                                 "local state (i.e. the building isn't nearby at all), then a query will be sent to the server to " +
                                 "globally search for the nearest building. This might cause performance issues if too many " +
                                 "players do this at once.")]
        private bool globalFallback;

        [SerializeField, InfoBox("The name displayed on the minimap, leave blank to use the building's name.")]
        private string trackerName;

        [SerializeField, Tooltip("Items whose combined quantity determines whether preparation is complete.")]
        private List<StaticData.Item> preparationItems;

        [SerializeField, Min(1)]
        private int preparationItemCount;

        [SerializeField, Tooltip("Track this building type until the preparation item count is met.")]
        private BuildingType preparationBuildingType;

        private BuildingType _trackedBuildingType;
        private BuildingType TrackedBuildingType => _trackedBuildingType ?? buildingType;
        private bool HasPreparationRequirement => preparationBuildingType != null
                                                  && preparationItemCount > 0
                                                  && preparationItems is { Count: > 0 };

        private bool _doneGlobalSearch;
        private QuestTrackTarget? globalSearchResult;

        public override void Activate()
        {
            ResetGlobalSearch();
            Player.Local.OnPlayerLargeTileChanged += OnPlayerLargeTileChanged;
            SpacetimeService.conn.Db.BuildingState.OnInsert += OnBuildingInsert;
            SpacetimeService.conn.Db.BuildingState.OnDelete += OnBuildingDelete;
            if (HasPreparationRequirement)
            {
                SpacetimeService.conn.Db.InventoryState.OnInsert += OnInventoryInsert;
                SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdate;
                SpacetimeService.conn.Db.InventoryState.OnDelete += OnInventoryDelete;
            }
            DetermineNearestBuilding();
        }

        public override void Deactivate()
        {
            Player.Local.OnPlayerLargeTileChanged -= OnPlayerLargeTileChanged;
            SpacetimeService.conn.Db.BuildingState.OnInsert -= OnBuildingInsert;
            SpacetimeService.conn.Db.BuildingState.OnDelete -= OnBuildingDelete;
            SpacetimeService.conn.Db.GlobalSearchState.OnUpdate -= OnGlobalSearchResult;
            if (HasPreparationRequirement)
            {
                SpacetimeService.conn.Db.InventoryState.OnInsert -= OnInventoryInsert;
                SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdate;
                SpacetimeService.conn.Db.InventoryState.OnDelete -= OnInventoryDelete;
            }
        }

        private void DetermineNearestBuilding()
        {
            if (SpacetimeService.conn?.IsActive != true)
            {
                return;
            }

            var targetBuildingType = buildingType;
            if (HasPreparationRequirement)
            {
                var itemIds = preparationItems.Where(item => item != null).Select(item => item.id).Distinct().ToArray();
                var inventories = InventoryState.GetNearbyDeployableInventories(Player.Local)
                    .Concat(new[] { Player.Local.Inventory, Player.Local.Wallet });
                var quantity = 0;
                foreach (var inventory in inventories)
                {
                    foreach (var id in itemIds)
                    {
                        quantity += inventory.QuantityOf(ItemType.Item, id);
                    }
                }
                if (quantity < preparationItemCount)
                {
                    targetBuildingType = preparationBuildingType;
                }
            }

            if (_trackedBuildingType != targetBuildingType)
            {
                _trackedBuildingType = targetBuildingType;
                ResetGlobalSearch();
            }

            var nearestLocal = FindNearestLocalBuilding();
            if (!globalFallback)
            {
                SetTarget(nearestLocal);
                return;
            }

            if (_doneGlobalSearch &&
                globalSearchResult.HasValue &&
                globalSearchResult.Value.CenterLocation.Region != Player.Local.SmallHexTileCoordinates.Region)
            {
                ResetGlobalSearch();
            }

            if (nearestLocal == null && !_doneGlobalSearch)
            {
                DoGlobalSearch();
            }

            // Local search always takes precedence over the global search.
            SetTarget(nearestLocal ?? globalSearchResult);
        }

        private void DoGlobalSearch()
        {
            SpacetimeService.conn.Db.GlobalSearchState.OnUpdate -= OnGlobalSearchResult;
            SpacetimeService.conn.Db.GlobalSearchState.OnUpdate += OnGlobalSearchResult;
            SpacetimeService.conn.Reducers.SearchForClosestBuildingType(TrackedBuildingType.id);
            _doneGlobalSearch = true;
        }

        private void ResetGlobalSearch()
        {
            _doneGlobalSearch = false;
            globalSearchResult = null;
            SetTarget(null);
        }

        private QuestTrackTarget? FindNearestLocalBuilding()
        {
            ulong nearestId = 0;
            var nearestDist = int.MaxValue;
            var nearestCoord = new SmallHexTile();
            var nearestName = "";

            foreach (var b in SpacetimeService.conn.Db.BuildingState.Iter())
            {
                if (!BuildingDesc.TryGet(b.BuildingDescriptionId, out var desc))
                {
                    continue;
                }

                if (desc.Functions.All(f => f.FunctionType != TrackedBuildingType.id))
                {
                    continue;
                }

                var location = LocationState.Get(b.EntityId);
                if (location == null)
                {
                    continue;
                }

                var dist = Player.Local.SmallHexTileCoordinates.DistanceTo(location.SmallHexTileCoordinates);
                if (dist >= nearestDist)
                {
                    continue;
                }

                nearestDist = dist;
                nearestId = b.EntityId;
                nearestCoord = location.SmallHexTileCoordinates;
                nearestName = desc.Name;
            }

            if (nearestId == 0)
            {
                return null;
            }

            return new QuestTrackTarget
            {
                EntityId = nearestId,
                CenterLocation = nearestCoord,
                EntityName = string.IsNullOrWhiteSpace(trackerName) ? nearestName : trackerName
            };
        }

        private void OnGlobalSearchResult(EventContext update, GlobalSearchState oldvalue, GlobalSearchState newvalue)
        {
            if (TrackedTarget == null && newvalue.EntityId == Player.LocalEntityId)
            {
                var coord = new SmallHexTile(newvalue.X, newvalue.Z, Dimensions.OVERWORLD);
                globalSearchResult = new QuestTrackTarget
                {
                    EntityId = newvalue.FoundEntityId,
                    CenterLocation = coord,
                    EntityName = string.IsNullOrWhiteSpace(trackerName) ? newvalue.FoundEntityName : trackerName
                };
                SetTarget(globalSearchResult);
            }
        }

        private void OnBuildingInsert(EventContext dbEvent, BuildingState insertedValue)
        {
            if (BuildingDesc.TryGet(insertedValue.BuildingDescriptionId, out var desc)
                && desc.Functions.Any(f => f.FunctionType == TrackedBuildingType.id))
            {
                DetermineNearestBuilding();
            }
        }

        private void OnBuildingDelete(EventContext dbEvent, BuildingState deletedvalue)
        {
            if (deletedvalue.EntityId != 0 && TrackedTarget != null &&
                TrackedTarget.Value.EntityId == deletedvalue.EntityId)
            {
                DetermineNearestBuilding();
            }
        }

        private void OnPlayerLargeTileChanged(Player player, LargeHexTile prevTile, LargeHexTile newTile)
        {
            DetermineNearestBuilding();
        }

        private void OnInventoryInsert(EventContext context, InventoryState inventory)
        {
            if (inventory.IsOwnedByPlayerOrTheirDeployable(Player.Local))
            {
                DetermineNearestBuilding();
            }
        }

        private void OnInventoryUpdate(EventContext context, InventoryState oldInventory, InventoryState newInventory)
        {
            OnInventoryInsert(context, newInventory);
        }

        private void OnInventoryDelete(EventContext context, InventoryState inventory)
        {
            DetermineNearestBuilding();
        }
    }
}