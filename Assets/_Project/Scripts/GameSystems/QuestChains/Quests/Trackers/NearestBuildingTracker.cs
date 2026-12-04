using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using Sirenix.OdinInspector;
using UnityEngine;
using Debug = System.Diagnostics.Debug;

namespace BitCraft.Onboarding.New
{
    public class NearestBuildingTracker : OnboardingQuestTracker
    {
        [SerializeField, Required]
        private List<Building> buildings;

        [SerializeField, InfoBox("When this is enabled, if the player doesn't have the target building in their " +
                                 "local state (i.e. the building isn't nearby at all), then a query will be sent to the server to " +
                                 "globally search for the nearest building. This might cause performance issues if too many " +
                                 "players do this at once. Try keep the number of buildings to search for as low as " +
                                 "possible too (no more than 3).")]
        private bool globalFallback;

        [SerializeField, InfoBox("The name displayed on the minimap, leave blank to use the building's name.")]
        private string trackerName;

        private bool _doneGlobalSearch;
        private QuestTrackTarget? globalSearchResult;

        public override void Activate()
        {
            ResetGlobalSearch();
            Player.Local.OnPlayerLargeTileChanged += OnPlayerLargeTileChanged;
            SpacetimeService.conn.Db.BuildingState.OnInsert += OnBuildingInsert;
            SpacetimeService.conn.Db.BuildingState.OnDelete += OnBuildingDelete;
            DetermineNearestBuilding();
        }

        public override void Deactivate()
        {
            Player.Local.OnPlayerLargeTileChanged -= OnPlayerLargeTileChanged;
            SpacetimeService.conn.Db.BuildingState.OnInsert -= OnBuildingInsert;
            SpacetimeService.conn.Db.BuildingState.OnDelete -= OnBuildingDelete;
            SpacetimeService.conn.Db.GlobalSearchState.OnUpdate -= OnGlobalSearchResult;
        }

        private void DetermineNearestBuilding()
        {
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
            SpacetimeService.conn.Reducers.SearchForClosestBuilding(buildings.Select(b => b.id).ToList());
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
            Building nearestBuilding = null;
            var nearestDist = int.MaxValue;
            var nearestCoord = new SmallHexTile();

            foreach (var target in buildings)
            {
                foreach (var b in SpacetimeService.conn.Db.BuildingState.BuildingDescriptionId.Filter(target.id))
                {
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

                    nearestId = b.EntityId;
                    nearestBuilding = target;
                    nearestDist = dist;
                    nearestCoord = location.SmallHexTileCoordinates;
                }
            }

            if (nearestId == 0)
            {
                return null;
            }

            return new QuestTrackTarget
            {
                EntityId = nearestId,
                CenterLocation = nearestCoord,
                EntityName = string.IsNullOrWhiteSpace(trackerName) ? nearestBuilding.DisplayName : trackerName
            };
        }

        private void OnGlobalSearchResult(EventContext update, GlobalSearchState oldvalue, GlobalSearchState newvalue)
        {
            if (TrackedTarget != null || newvalue.EntityId != Player.LocalEntityId)
            {
                return;
            }

            var coord = new SmallHexTile(newvalue.X, newvalue.Z, Dimensions.OVERWORLD);
            globalSearchResult = new QuestTrackTarget
            {
                EntityId = newvalue.FoundEntityId,
                CenterLocation = coord,
                EntityName = string.IsNullOrWhiteSpace(trackerName) ? newvalue.FoundEntityName : trackerName
            };
            SetTarget(globalSearchResult);
        }

        private void OnBuildingInsert(EventContext dbEvent, BuildingState insertedValue)
        {
            var isCorrectBuilding = buildings.Any(b => b.id == insertedValue.BuildingDescriptionId);
            if (!isCorrectBuilding)
            {
                return;
            }

            DetermineNearestBuilding();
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
    }
}