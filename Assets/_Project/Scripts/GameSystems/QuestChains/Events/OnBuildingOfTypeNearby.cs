using System;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class OnBuildingOfTypeNearby : OnboardingEvent
    {
        [SerializeField]
        private BuildingType buildingType;

        [SerializeField]
        private int smallTileDistance = 10;

        public BuildingType BuildingType => buildingType;

        public override string Description =>
            $"Triggers when the player is within {smallTileDistance} small hexes of a particular building type.";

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
            if (BuildingDesc.TryGet(insertedValue.BuildingDescriptionId, out var desc)
                && desc.Functions.Any(f => f.FunctionType == buildingType.id))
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
                    if (!BuildingDesc.TryGet(b.BuildingDescriptionId, out var desc))
                    {
                        return false;
                    }
                    if (desc.Functions.All(f => f.FunctionType != buildingType.id))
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
