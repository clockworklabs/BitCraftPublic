using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class NearestPlaceableTracker : OnboardingQuestTracker
    {
        [SerializeField, Required]
        private List<Placeable> placeables;

        [SerializeField]
        private bool requireLocalPlayerOwnership = true;

        [SerializeField, InfoBox("The name displayed on the minimap; leave blank to use the placeable's name.")]
        private string trackerName;

        public override void Activate()
        {
            SetTarget(null);
            Player.Local.OnPlayerLargeTileChanged += OnPlayerLargeTileChanged;
            SpacetimeService.conn.Db.PlaceableState.OnInsert += PlaceableStateOnInsert;
            SpacetimeService.conn.Db.PlaceableState.OnUpdate += PlaceableStateOnUpdate;
            SpacetimeService.conn.Db.PlaceableState.OnDelete += PlaceableStateOnDelete;
            DetermineNearestPlaceable();
        }

        public override void Deactivate()
        {
            Player.Local.OnPlayerLargeTileChanged -= OnPlayerLargeTileChanged;
            SpacetimeService.conn.Db.PlaceableState.OnInsert -= PlaceableStateOnInsert;
            SpacetimeService.conn.Db.PlaceableState.OnUpdate -= PlaceableStateOnUpdate;
            SpacetimeService.conn.Db.PlaceableState.OnDelete -= PlaceableStateOnDelete;
        }

        private void DetermineNearestPlaceable()
        {
            SetTarget(FindNearestLocalPlaceable());
        }

        private QuestTrackTarget? FindNearestLocalPlaceable()
        {
            if (placeables == null)
            {
                return null;
            }

            ulong nearestId = 0;
            Placeable nearestPlaceable = null;
            var nearestDistance = int.MaxValue;
            var nearestCoordinates = new SmallHexTile();

            foreach (var target in placeables.Where(p => p != null))
            {
                foreach (var state in SpacetimeService.conn.Db.PlaceableState.PlaceableId.Filter(target.id))
                {
                    if (requireLocalPlayerOwnership && state.OwnerEntityId != Player.LocalEntityId)
                    {
                        continue;
                    }

                    var location = LocationState.Get(state.EntityId);
                    if (location == null)
                    {
                        continue;
                    }

                    var distance = Player.Local.SmallHexTileCoordinates.DistanceTo(location.SmallHexTileCoordinates);
                    if (distance >= nearestDistance)
                    {
                        continue;
                    }

                    nearestId = state.EntityId;
                    nearestPlaceable = target;
                    nearestDistance = distance;
                    nearestCoordinates = location.SmallHexTileCoordinates;
                }
            }

            if (nearestId == 0)
            {
                return null;
            }

            return new QuestTrackTarget
            {
                EntityId = nearestId,
                CenterLocation = nearestCoordinates,
                EntityName = string.IsNullOrWhiteSpace(trackerName) ? nearestPlaceable.DisplayName : trackerName
            };
        }

        private void PlaceableStateOnInsert(EventContext context, PlaceableState row)
        {
            if (IsTrackedType(row.PlaceableId))
            {
                DetermineNearestPlaceable();
            }
        }

        private void PlaceableStateOnUpdate(EventContext context, PlaceableState oldRow, PlaceableState newRow)
        {
            if (IsTrackedType(oldRow.PlaceableId) || IsTrackedType(newRow.PlaceableId))
            {
                DetermineNearestPlaceable();
            }
        }

        private void PlaceableStateOnDelete(EventContext context, PlaceableState row)
        {
            if (TrackedTarget != null && TrackedTarget.Value.EntityId == row.EntityId)
            {
                DetermineNearestPlaceable();
            }
        }

        private void OnPlayerLargeTileChanged(Player player, LargeHexTile previousTile, LargeHexTile newTile)
        {
            DetermineNearestPlaceable();
        }

        private bool IsTrackedType(int placeableId)
        {
            return placeables != null && placeables.Any(p => p != null && p.id == placeableId);
        }
    }
}