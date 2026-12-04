using System.Collections.Generic;
using BitCraft.Spacetime;
using BitCraft.WorldGeneration_4_0.Biomes;
using UnityEngine;
using Random = System.Random;

namespace BitCraft
{
    public static class T_PlacementUtilities
    {
        public static int PlacementBatchSize = 1;

        public static bool FindRegionIdForLocation(Vector3 worldLocation, out int regionId, out SmallHexTile smallHexTile)
        {
            regionId = 0;
            smallHexTile = SmallHexTile.FromPosition(worldLocation, 1);
            var chunk = smallHexTile.ChunkCoordinates;
            foreach (var connInfo in T_WorldControllerConnection.SpacetimeDbNetworkManager.RegionConnections)
            {
                var connRegionId = connInfo.Key;
                var conn = connInfo.Value.Connection as DbConnection;

                var worldRegionState = conn.Db.WorldRegionState.Id.Find(0);
                if (chunk.X < worldRegionState.RegionMinChunkX | chunk.Z < worldRegionState.RegionMinChunkZ |
                    chunk.X > worldRegionState.RegionMaxChunkX | chunk.Z > worldRegionState.RegionMaxChunkZ)
                {
                    continue;
                }

                regionId = connRegionId;
                return true;
            }

            return false;
        }

        public static bool FindWorldBounds(out (Vector3, Vector3) bounds)
        {
            bounds = (Vector3.zero, Vector3.zero);

            var minX = int.MaxValue;
            var minZ = int.MaxValue;
            var maxX = int.MinValue;
            var maxZ = int.MinValue;
            foreach (var connInfo in T_WorldControllerConnection.SpacetimeDbNetworkManager.RegionConnections)
            {
                var connMan = connInfo.Value;
                var conn = connMan.Connection as DbConnection;
                var worldRegionState = conn.Db.WorldRegionState.Id.Find(0);

                if (worldRegionState.RegionMinChunkX < minX)
                {
                    minX = worldRegionState.RegionMinChunkX;
                }

                if (worldRegionState.RegionMinChunkZ < minZ)
                {
                    minZ = worldRegionState.RegionMinChunkZ;
                }

                if (worldRegionState.RegionMaxChunkX > maxX)
                {
                    maxX = worldRegionState.RegionMaxChunkX;
                }

                if (worldRegionState.RegionMaxChunkZ > maxZ)
                {
                    maxZ = worldRegionState.RegionMaxChunkZ;
                }
            }

            var offsetMin = GetMinLargeTileCoords(minX, minZ);
            var largeMin = new LargeHexTile(offsetMin);
            var worldMin = largeMin.ToCenterPosition();

            var offsetMax = GetMaxLargeTileCoords(maxX, maxZ);
            var largeMax = new LargeHexTile(offsetMax);
            var worldMax = largeMax.ToCenterPosition();

            bounds.Item1 = worldMin;
            bounds.Item2 = worldMax;
            return true;
        }

        public static bool FindRegionBoundsForLocation(Vector3 worldLocation, out int regionId, out (Vector3, Vector3) bounds)
        {
            regionId = 0;

            bounds = (Vector3.zero, Vector3.zero);
            if (!FindRegionIdForLocation(worldLocation, out regionId, out _) ||
                !T_WorldControllerConnection.SpacetimeDbNetworkManager.TryGetRegionConnection(regionId, out var connMan)) return false;

            var conn = connMan.Connection as DbConnection;
            var worldRegionState = conn.Db.WorldRegionState.Id.Find(0);

            var offsetMin = GetMinLargeTileCoordsInRegion(worldRegionState);
            var largeMin = new LargeHexTile(offsetMin);
            var worldMin = largeMin.ToCenterPosition();

            var offsetMax = GetMaxLargeTileCoordsInRegion(worldRegionState);
            var largeMax = new LargeHexTile(offsetMax);
            var worldMax = largeMax.ToCenterPosition();

            bounds.Item1 = worldMin;
            bounds.Item2 = worldMax;
            return true;
        }

        public static HexDirection RandomFlatDirection(int seed, Random rng)
        {
            var dirs = HexDirectionExtensions.Flat;
            return dirs[rng.Next(dirs.Length)];
        }

        public static OffsetCoordinates GetMinLargeTileCoordsInRegion(WorldRegionState worldRegionState)
        {
            return GetMinLargeTileCoords(worldRegionState.RegionMinChunkX, worldRegionState.RegionMinChunkZ);
        }

        private static OffsetCoordinates GetMinLargeTileCoords(int regionMinChunkX, int regionMinChunkZ)
        {
            var x = regionMinChunkX * TerrainChunkState.Width;
            var z = regionMinChunkZ * TerrainChunkState.Height;
            return new OffsetCoordinates(x, z, Dimensions.OVERWORLD);
        }

        public static OffsetCoordinates GetMaxLargeTileCoordsInRegion(WorldRegionState worldRegionState)
        {
            return GetMaxLargeTileCoords(worldRegionState.RegionMaxChunkX, worldRegionState.RegionMaxChunkZ);
        }

        private static OffsetCoordinates GetMaxLargeTileCoords(int regionMaxChunkX, int regionMaxChunkZ)
        {
            var x = regionMaxChunkX * TerrainChunkState.Width + TerrainChunkState.Width - 1;
            var z = regionMaxChunkZ * TerrainChunkState.Height + TerrainChunkState.Height - 1;
            return new OffsetCoordinates(x, z, Dimensions.OVERWORLD);
        }


        public static int GetBiomeIndex(List<BiomeDefinition> biomes, BiomeDefinition biome)
        {
            if (biomes is not { Count: > 0 })
            {
                return -1;
            }

            for (int i = 0, n = biomes.Count; i < n; i++)
            {
                if (biomes[i] == biome)
                {
                    return i;
                }
            }

            return -1;
        }

    }
}