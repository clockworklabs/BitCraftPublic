using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class OnResourceNearby : OnboardingEvent
    {
        [SerializeField]
        private Resource resource;

        public int ResourceId => resource != null ? resource.id : 0;

        [SerializeField]
        private int smallTileDistance = 10;

        public override string Description =>
            $"Triggers when the player is within {smallTileDistance} small hexes of a particular resource.";

        public override void Activate()
        {
            base.Activate();
            Player.Local.OnPlayerLargeTileChanged += OnPlayerLargeTileChanged;
            SpacetimeService.conn.Db.ResourceState.OnInsert += OnResourceInserted;
        }

        public override void Deactivate()
        {
            base.Deactivate();
            Player.Local.OnPlayerLargeTileChanged -= OnPlayerLargeTileChanged;
            SpacetimeService.conn.Db.ResourceState.OnInsert -= OnResourceInserted;
        }

        private void OnPlayerLargeTileChanged(Player player, LargeHexTile prevtile, LargeHexTile newtile)
        {
            Check();
        }

        private void OnResourceInserted(EventContext dbEvent, ResourceState insertedvalue)
        {
            if (insertedvalue.ResourceId == resource.id)
            {
                Check();
            }
        }

        private void Check()
        {
            var playerCoord = Player.Local.SmallHexTileCoordinates;
            var success = SpacetimeService.conn.Db.ResourceState.Iter()
                .Any(r =>
                {
                    if (r.ResourceId != resource.id)
                    {
                        return false;
                    }

                    var smallTile = GameState.Coordinates(r.EntityId);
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