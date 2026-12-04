using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using static WorldPathFinder;

namespace BitCraft
{
    public static class LightCache
    {
        /* light source count illuminating this tile*/
        private static readonly Dictionary<SmallHexTile, int> illuminatedTileCount = new Dictionary<SmallHexTile, int>();
        public static event Action OnLightCacheUpdated;

        public static void Init()
        {
            SpacetimeService.conn.Db.LightSourceState.OnInsert += LightSourceState_OnInsert;
            SpacetimeService.conn.Db.LightSourceState.OnBeforeDelete += LightSourceState_OnBeforeDelete;
            SpacetimeService.conn.Db.LocationState.OnUpdate +=  LocationState_OnUpdate;
        }

        private static void LightSourceState_OnInsert(EventContext dbEvent, LightSourceState insertedValue)
        {
            IncrementTilesByLightSource(insertedValue.EntityId, LocationState.Get(insertedValue.EntityId));
            OnLightCacheUpdated?.Invoke();
        }

        private static void LightSourceState_OnBeforeDelete(EventContext dbEvent, LightSourceState deletedValue)
        {
            DecrementTilesByLightSource(deletedValue.EntityId, LocationState.Get(deletedValue.EntityId));
            OnLightCacheUpdated?.Invoke();
        }

        private static void LocationState_OnUpdate(EventContext update, LocationState oldValue, LocationState newValue)
        {
            if (SpacetimeService.conn.Db.LightSourceState.EntityId.Find(oldValue.EntityId) == null)
            {
                return;
            }
            DecrementTilesByLightSource(oldValue.EntityId, oldValue);
            IncrementTilesByLightSource(newValue.EntityId, newValue);
            OnLightCacheUpdated?.Invoke();
        }

        private static void IncrementTilesByLightSource(ulong entityId, LocationState locationState)
        {
            int radius = (int)SpacetimeService.conn.Db.LightSourceState.EntityId.Find(entityId).Radius;
            SmallHexTile coord = locationState.SmallHexTileCoordinates;

            var enumerator = SmallHexTile.CoordinatesInRadius(coord, radius);

            foreach (var tile in enumerator)
            {
                if (illuminatedTileCount.TryGetValue(tile, out int value))
                {
                    illuminatedTileCount[tile] = value + 1;
                }
                else
                {
                    illuminatedTileCount[tile] = 1;
                }
            }
        }

        private static void DecrementTilesByLightSource(ulong entityId, LocationState locationState)
        {
            int radius = (int)SpacetimeService.conn.Db.LightSourceState.EntityId.Find(entityId).Radius;
            SmallHexTile coord = locationState.SmallHexTileCoordinates;

            var enumerator = SmallHexTile.CoordinatesInRadius(coord, radius);

            foreach (var tile in enumerator)
            {
                illuminatedTileCount[tile] -= 1;

                if (illuminatedTileCount[tile] == 0)
                {
                    illuminatedTileCount.Remove(tile);
                }
            }
        }

        public static bool IsTileIlluminated(SmallHexTile tile)
        {
            if (illuminatedTileCount.TryGetValue(tile, out int value))
            {
                return value > 0;
            }

            return false;
        }
    }
}
