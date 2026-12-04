using System.Collections.Generic;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class OnPlaceableNearby : OnboardingEvent
    {
        [SerializeField]
        private Placeable placeable;

        [SerializeField]
        private List<Placeable> additionalPlaceables;

        [SerializeField]
        private int smallTileDistance = 10;

        [SerializeField]
        private bool requireLocalPlayerOwnership = true;

        public override string Description =>
            $"Triggers when any selected placeable is within {smallTileDistance} small hexes of the local player.";

        public override void Activate()
        {
            base.Activate();
            Player.Local.OnPlayerLargeTileChanged += OnPlayerLargeTileChanged;
            SpacetimeService.conn.Db.PlaceableState.OnInsert += PlaceableStateOnInsert;
            SpacetimeService.conn.Db.PlaceableState.OnUpdate += PlaceableStateOnUpdate;
            Check();
        }

        public override void Deactivate()
        {
            base.Deactivate();
            Player.Local.OnPlayerLargeTileChanged -= OnPlayerLargeTileChanged;
            SpacetimeService.conn.Db.PlaceableState.OnInsert -= PlaceableStateOnInsert;
            SpacetimeService.conn.Db.PlaceableState.OnUpdate -= PlaceableStateOnUpdate;
        }

        private void PlaceableStateOnInsert(EventContext context, PlaceableState row)
        {
            if (MatchesPlaceable(row.PlaceableId))
            {
                Check();
            }
        }

        private void PlaceableStateOnUpdate(EventContext context, PlaceableState oldRow, PlaceableState newRow)
        {
            if (MatchesPlaceable(oldRow.PlaceableId) || MatchesPlaceable(newRow.PlaceableId))
            {
                Check();
            }
        }

        private void OnPlayerLargeTileChanged(Player player, LargeHexTile previousTile, LargeHexTile newTile)
        {
            Check();
        }

        private IEnumerable<Placeable> SelectedPlaceables()
        {
            if (placeable != null)
            {
                yield return placeable;
            }

            if (additionalPlaceables != null)
            {
                foreach (var additionalPlaceable in additionalPlaceables)
                {
                    if (additionalPlaceable != null)
                    {
                        yield return additionalPlaceable;
                    }
                }
            }
        }

        private bool MatchesPlaceable(int placeableId)
        {
            foreach (var target in SelectedPlaceables())
            {
                if (target.id == placeableId)
                {
                    return true;
                }
            }

            return false;
        }

        private void Check()
        {
            var playerCoordinates = Player.Local.SmallHexTileCoordinates;
            foreach (var target in SelectedPlaceables())
            {
                foreach (var state in SpacetimeService.conn.Db.PlaceableState.PlaceableId.Filter(target.id))
                {
                    if (requireLocalPlayerOwnership && state.OwnerEntityId != Player.LocalEntityId)
                    {
                        continue;
                    }

                    var location = LocationState.Get(state.EntityId);
                    if (location != null && location.SmallHexTileCoordinates.DistanceTo(playerCoordinates) <= smallTileDistance)
                    {
                        TriggerEvent();
                        return;
                    }
                }
            }
        }
    }
}
