using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class OnBuildingNearby : OnboardingEvent
    {
        [SerializeField]
        private List<Building> buildings;

        [SerializeField]
        private int smallTileDistance = 10;

        public List<Building> Buildings => buildings;

        public override string Description =>
            $"Triggers when the player is within {smallTileDistance} small hexes of any of these buildings.";

        public override void Activate()
        {
            base.Activate();
            Player.Local.OnPlayerLargeTileChanged += OnPlayerLargeTileChanged;
            SpacetimeService.conn.Db.BuildingState.OnInsert += OnBuildingInsert;
        }

        public override void Deactivate()
        {
            base.Deactivate();
            Player.Local.OnPlayerLargeTileChanged -= OnPlayerLargeTileChanged;
            SpacetimeService.conn.Db.BuildingState.OnInsert -= OnBuildingInsert;
        }

        private void OnPlayerLargeTileChanged(Player player, LargeHexTile prevTile, LargeHexTile newTile)
        {
            Check();
        }

        private void OnBuildingInsert(EventContext dbEvent, BuildingState insertedValue)
        {
            if (buildings == null)
            {
                return;
            }

            if (buildings.Any(b => b.id == insertedValue.BuildingDescriptionId))
            {
                Check();
            }
        }

        private void Check()
        {
            var playerCoord = Player.Local.SmallHexTileCoordinates;
            var success = SpacetimeService.conn.Db.BuildingState.Iter()
                .Any(b =>
                {
                    var isCorrectBuilding = buildings.Any(x => x.id == b.BuildingDescriptionId);
                    if (!isCorrectBuilding)
                    {
                        return false;
                    }

                    var smallTile = GameState.Coordinates(b.EntityId);
                    if (smallTile == default)
                    {
                        return false;
                    }

                    return smallTile.DistanceTo(playerCoord) <= smallTileDistance;
                });

            if (success)
            {
                TriggerEvent();
            }
        }
    }
}
