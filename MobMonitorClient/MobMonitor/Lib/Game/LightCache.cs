using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using static WorldPathFinder;

namespace BitCraft
{
    public static class LightCache
    {
        /* light source count illuminating this tile*/
        private static readonly Dictionary<SmallHexTile, int> illuminatedTileCount = [];
        public static event Action OnLightCacheUpdated;

        public static void Init()
        {
            SpacetimeRegionService.Conn.Db.LightSourceState.OnInsert += LightSourceState_OnInsert;
            SpacetimeRegionService.Conn.Db.LightSourceState.OnUpdate += LightSourceState_OnUpdate;
            SpacetimeRegionService.Conn.Db.LightSourceState.OnBeforeDelete += LightSourceState_OnBeforeDelete;
            SpacetimeRegionService.Conn.Db.LocationState.OnUpdate += LocationState_OnUpdate;
        }

        private static void LightSourceState_OnUpdate(EventContext dbEvent, LightSourceState oldValue, LightSourceState newValue)
        {
            DecrementTilesByLightSource(oldValue, LocationState.Get(oldValue.EntityId));
            IncrementTilesByLightSource(newValue, LocationState.Get(newValue.EntityId));
            OnLightCacheUpdated?.Invoke();
        }

        private static void LightSourceState_OnInsert(EventContext dbEvent, LightSourceState insertedValue)
        {
            IncrementTilesByLightSource(insertedValue, LocationState.Get(insertedValue.EntityId));
            OnLightCacheUpdated?.Invoke();
        }

        private static void LightSourceState_OnBeforeDelete(EventContext dbEvent, LightSourceState deletedValue)
        {
            DecrementTilesByLightSource(deletedValue, LocationState.Get(deletedValue.EntityId));
            OnLightCacheUpdated?.Invoke();
        }

        private static void LocationState_OnUpdate(EventContext dbEvent, LocationState oldValue, LocationState newValue)
        {
            if (SpacetimeRegionService.Conn.Db.LightSourceState.EntityId.Find(oldValue.EntityId) == null)
            {
                return;
            }
            DecrementTilesByLightSource(SpacetimeRegionService.Conn.Db.LightSourceState.EntityId.Find(oldValue.EntityId), oldValue);
            IncrementTilesByLightSource(SpacetimeRegionService.Conn.Db.LightSourceState.EntityId.Find(newValue.EntityId), newValue);
            OnLightCacheUpdated?.Invoke();
        }

        private static void IncrementTilesByLightSource(LightSourceState state, LocationState locationState)
        {
            int radius = (int)state.Radius;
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

        private static void DecrementTilesByLightSource(LightSourceState state, LocationState locationState)
        {
            int radius = (int)state.Radius;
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

        public static List<SmallHexTile> ClosestUnlitGroundTiles(SmallHexTile tile, PathfindingDesc pathfindingSettings, int count)
        {
            var tiles = new List<SmallHexTile>();

            if (!IsTileIlluminated(tile))
            {
                return tiles;
            }

            List<SmallHexTile> processed = [];

            Queue<SmallHexTile> open = new(128);
            open.Enqueue(tile);
            int limit = 2000;
            while (open.Count > 0 && --limit > 0)
            {
                var cur = open.Dequeue();
                var elevation = TerrainChunks.GetElevation(cur.ParentLargeTile);

                // DAB Note: It could be nice to use EdgesForSmallTile for tile validation. Maybe in a future iteration.
                foreach (var n in cur.ImmediateNeighbors)
                {
                    if (!open.Contains(n) && !processed.Contains(n))
                    {
                        if (TerrainChunks.GetWaterLevelInt(n.ParentLargeTile) > pathfindingSettings.MaxWaterDepth || FootprintTileState.IsHitbox(n))
                        {
                            // This tile will never be walkable
                            processed.Add(cur);
                            continue;
                        }
                        var delta = TerrainChunks.GetElevation(n.ParentLargeTile) - elevation;
                        if (delta < pathfindingSettings.MaxClimbDownElevation || delta > pathfindingSettings.MaxClimbUpElevation)
                        {
                            // This tile might be processed eventually, but not from this neighbor
                            continue;
                        }
                        if (!IsTileIlluminated(n))
                        {
                            tiles.Add(n);
                            if (tiles.Count >= count)
                            {
                                return tiles;
                            }
                        }
                        processed.Add(cur);
                        open.Enqueue(n);
                    }
                }
            }
            // Didn't find enough unlit tiles, still return what we might have
            return tiles;
        }


    }
}

