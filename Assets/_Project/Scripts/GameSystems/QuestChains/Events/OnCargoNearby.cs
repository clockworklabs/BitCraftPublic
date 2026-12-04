using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class OnCargoNearby : OnboardingEvent
    {
        [SerializeField]
        private Cargo cargo;

        [SerializeField]
        private int smallTileDistance = 10;

        public override string Description =>
            $"Triggers when the player is within {smallTileDistance} small hexes of a particular cargo.";

        public override void Activate()
        {
            base.Activate();

            TriggerEvent();
            /*
            Player.Local.OnPlayerLargeTileChanged += OnPlayerLargeTileChanged;
            SpacetimeService.conn.Db.CargoState.OnInsert += OnCargoInsert;
            */
        }

        public override void Deactivate()
        {
            base.Deactivate();
            /*
            Player.Local.OnPlayerLargeTileChanged -= OnPlayerLargeTileChanged;
            SpacetimeService.conn.Db.CargoState.OnInsert -= OnCargoInsert;
            */
        }

        /*
        private void OnPlayerLargeTileChanged(Player player, LargeHexTile prevTile, LargeHexTile newTile)
        {
            Check();
        }

        private void OnCargoInsert(EventContext dbEvent, CargoState insertedValue)
        {
            if (insertedValue.DescriptionId == cargo.id)
            {
                Check();
            }
        }

        private void Check()
        {
            var playerCoord = Player.Local.SmallHexTileCoordinates;
            var success = SpacetimeService.conn.Db.CargoState.Iter()
                .Any(c =>
                {
                    if (c.DescriptionId != cargo.id)
                    {
                        return false;
                    }

                    var smallTile = GameState.Coordinates(c.EntityId);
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
        */
    }
}