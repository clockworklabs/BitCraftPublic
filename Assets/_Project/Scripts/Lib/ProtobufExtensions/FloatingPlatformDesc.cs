using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BitCraft.Spacetime
{
    /// <summary>
    /// Completed floating platforms, by terrain cell. Gameplay terrain uses the configured offset from water level,
    /// while decks stay visually at water level and the terrain renderer draws the original seabed.
    /// </summary>
    public static class FloatingPlatforms
    {
        private static readonly Dictionary<LargeHexTile, ulong> PlatformByCell = new();
        private static readonly Dictionary<ulong, LargeHexTile> CellByPlatform = new();
        //Platform buildings whose LocationState hasn't arrived yet
        private static readonly HashSet<ulong> PendingLocation = new();

        public static void RegisterHandlers()
        {
            var db = SpacetimeService.conn.Db;
            db.BuildingState.OnInsert += (ctx, building) =>
            {
                if (FloatingPlatformDesc.IsFloatingPlatform(building.BuildingDescriptionId))
                {
                    TryRegister(building.EntityId);
                }
            };
            db.BuildingState.OnDelete += (ctx, building) => Unregister(building.EntityId);
            db.LocationState.OnInsert += (ctx, location) =>
            {
                if (PendingLocation.Count > 0 && PendingLocation.Contains(location.EntityId))
                {
                    TryRegister(location.EntityId);
                }
            };
        }

        private static void TryRegister(ulong buildingEntityId)
        {
            var location = SpacetimeService.conn.Db.LocationState.EntityId.Find(buildingEntityId);
            if (location == null)
            {
                PendingLocation.Add(buildingEntityId);
                return;
            }
            PendingLocation.Remove(buildingEntityId);
            var cell = location.SmallHexTileCoordinates.ParentLargeTile;
            PlatformByCell[cell] = buildingEntityId;
            CellByPlatform[buildingEntityId] = cell;
            RefreshTerrain(cell);
        }

        private static void Unregister(ulong buildingEntityId)
        {
            PendingLocation.Remove(buildingEntityId);
            if (CellByPlatform.Remove(buildingEntityId, out var cell))
            {
                PlatformByCell.Remove(cell);
                RefreshTerrain(cell);
            }
        }

        public static bool HasAny => PlatformByCell.Count > 0;

        public static bool IsPlatformCell(LargeHexTile cell) => PlatformByCell.ContainsKey(cell);

        /// <summary>
        /// The cell of a completed platform building. False for anything else, including placement previews.
        /// </summary>
        public static bool TryGetCell(ulong buildingEntityId, out LargeHexTile cell) => CellByPlatform.TryGetValue(buildingEntityId, out cell);

        /// <summary>
        /// The elevation the terrain should be drawn at: the original elevation (seabed) under floating platforms, the actual elevation
        /// everywhere else.
        /// </summary>
        public static int RenderElevation(LargeHexTile cell, int elevation, int originalElevation)
        {
            return PlatformByCell.Count > 0 && PlatformByCell.ContainsKey(cell) ? originalElevation : elevation;
        }

        /// <inheritdoc cref="RenderElevation(LargeHexTile, int, int)"/>
        public static int RenderElevation(LargeHexTile cell, int elevation)
        {
            if (PlatformByCell.Count == 0 || !PlatformByCell.ContainsKey(cell))
            {
                return elevation;
            }
            return TerrainChunks.TryGetOriginalElevation(cell, out var originalElevation) ? originalElevation : elevation;
        }

        /// <summary>
        /// World height of the platform deck at the given position, if it is over a floating platform. The terrain collider there sits at
        /// the seabed, so systems that raycast for the ground (e.g. cart/wagon wheels) need this to rest on the deck instead.
        /// </summary>
        public static bool TryGetDeckHeight(Vector3 position, out float deckY)
        {
            deckY = 0f;
            if (PlatformByCell.Count == 0)
            {
                return false;
            }
            var cell = LargeHexTile.FromPosition(position, Dimensions.CurrentDimensionId);
            if (!PlatformByCell.ContainsKey(cell))
            {
                return false;
            }
            deckY = TerrainChunks.GetWaterLevelInt(cell);
            return true;
        }

        public static float BuildingVisualElevation(int buildingDescId, SmallHexTile tile)
        {
            return FloatingPlatformDesc.IsFloatingPlatform(buildingDescId) || IsPlatformCell(tile.ParentLargeTile)
                ? TerrainChunks.GetWaterLevelInt(tile.ParentLargeTile)
                : TerrainChunks.GetElevation(tile);
        }

        private static void RefreshTerrain(LargeHexTile cell)
        {
            //The chunk update that raised/restored the cell normally comes in the same transaction as the building, but on the initial
            //subscription the chunk can arrive first, so make sure it's redrawn with the right seabed.
            var chunk = TerrainChunks.GetTerrainChunk(cell);
            if (chunk != null)
            {
                MainSceneController.Shared?.HexTerrainData?.SetChunkData(chunk);
            }
        }
    }

    public partial class FloatingPlatformDesc
    {
        public static FloatingPlatformDesc Get(int buildingDescId) => SpacetimeService.conn?.Db.FloatingPlatformDesc.BuildingId.Find(buildingDescId);

        public static bool TryGet(int buildingDescId, out FloatingPlatformDesc result)
        {
            result = Get(buildingDescId);
            return result != null;
        }

        public static bool IsFloatingPlatform(int buildingDescId) => Get(buildingDescId) != null;

        public static bool IsFloatingPlatform(BuildingDesc buildingDesc) => buildingDesc != null && IsFloatingPlatform(buildingDesc.Id);

        /// <summary>
        /// Small tiles standing on a platform cell: its 7 inner tiles and its 6 corners. Mirrors `tiles_on_cell` on the server.
        /// </summary>
        public static IEnumerable<SmallHexTile> TilesOnCell(LargeHexTile cell)
        {
            foreach (var tile in SmallHexTile.CoordinatesInRadius(cell.CenterTile, 2))
            {
                if (tile.ParentLargeTile == cell)
                {
                    yield return tile;
                    continue;
                }
                if (tile.IsCorner)
                {
                    var (a, b, c) = tile.TerrainCoordinates();
                    if (a == cell || b == cell || c == cell)
                    {
                        yield return tile;
                    }
                }
            }
        }

        /// <summary>
        /// Returns the completed floating platform building whose platform footprint covers the given small tile (project sites are ignored).
        /// </summary>
        public static bool TryGetPlatformAt(SmallHexTile tile, out BuildingState building)
        {
            building = null;
            if (!FootprintTileState.TryGetFootprintsOnLocation(tile, out var footprints))
            {
                return false;
            }
            foreach (var footprint in footprints)
            {
                if (footprint.FootprintType != FootprintType.Platform)
                {
                    continue;
                }
                var candidate = SpacetimeService.conn.Db.BuildingState.EntityId.Find(footprint.OwnerEntityId);
                if (candidate != null && IsFloatingPlatform(candidate.BuildingDescriptionId))
                {
                    building = candidate;
                    return true;
                }
            }
            return false;
        }

        public static IEnumerable<BuildingState> GetPlatformsAt(SmallHexTile tile)
        {
            var (a, b, c) = tile.TerrainCoordinates();
            if (TryGetPlatformAt(a.CenterTile, out var first))
            {
                yield return first;
            }
            if (b != a && TryGetPlatformAt(b.CenterTile, out var second))
            {
                yield return second;
            }
            if (c != a && c != b && TryGetPlatformAt(c.CenterTile, out var third))
            {
                yield return third;
            }
        }

        /// <summary>
        /// Elevation at which the placement ghost of a platform is shown: on the water surface.
        /// </summary>
        public static float PlacementElevation(SmallHexTile coordinates)
        {
            if (TerrainChunks.ElevationAndWaterLevelInt(coordinates.ParentLargeTile, out var elevation, out var waterLevel))
            {
                return Mathf.Max(elevation, waterLevel);
            }
            return TerrainChunks.GetElevation(coordinates);
        }

        /// <summary>
        /// Client-side mirror of `ProjectSiteState::validate_floating_platform_cell` on the server.
        /// </summary>
        public string ValidateCell(LargeHexTile cell)
        {
            if (!TerrainChunks.ElevationAndWaterLevelInt(cell, out var elevation, out var waterLevel))
            {
                return "Invalid location";
            }
            var depth = waterLevel - elevation;
            if (depth <= 0 || depth < MinWaterDepth)
            {
                return "The water is too shallow here";
            }
            if (depth > MaxWaterDepth)
            {
                return "The water is too deep here";
            }
            if (AllowedBiomes != null && AllowedBiomes.Count > 0)
            {
                if (!TerrainChunks.TryGetBiome(cell, out var biome) || !AllowedBiomes.Contains(biome))
                {
                    return "Can't build this in this biome";
                }
            }
            return null;
        }

        /// <summary>
        /// Validates a whole platform footprint: centered on a terrain cell, every non-perimeter tile over valid water with a flat water surface.
        /// </summary>
        /// <summary>
        /// Client-side mirror of `validate_platform_limit` on the server. Only sees the buildings the client is subscribed to, so the
        /// server stays authoritative; this just gives early feedback on the placement ghost.
        /// </summary>
        public string ValidatePlayerLimit()
        {
            if (MaxPerPlayer <= 0)
            {
                return null;
            }
            var localPlayer = Player.LocalEntityId;
            var built = SpacetimeService.conn.Db.BuildingState.BuildingDescriptionId.Filter(BuildingId)
                .Count(b => b.ConstructedByPlayerEntityId == localPlayer);
            if (built < MaxPerPlayer)
            {
                return null;
            }
            var name = SpacetimeService.conn.Db.BuildingDesc.Id.Find(BuildingId)?.Name ?? "platform";
            return $"You can't have more than {{0}} {{1}}s placed at once|~{MaxPerPlayer}|~{name}";
        }

        private static bool IsTooCloseToRegionEdge(SmallHexTile center)
        {
            var margin = SpacetimeService.conn.Db.ParametersDesc.Version.Find(0)?.FloatingPlatformRegionEdgeMarginChunks ?? 0;
            var region = WorldRegionState.Region;
            if (region == null)
            {
                return false;
            }
            var chunk = center.ChunkCoordinates;
            return chunk.X < region.RegionMinChunkX + margin
                || chunk.Z < region.RegionMinChunkZ + margin
                || chunk.X > region.RegionMaxChunkX - margin
                || chunk.Z > region.RegionMaxChunkZ - margin;
        }

        public string ValidatePlacement(List<(SmallHexTile, FootprintType)> footprint, SmallHexTile center)
        {
            if (center.Dimension != Dimensions.OVERWORLD)
            {
                return "Floating platforms can only be built outside";
            }
            if (!center.IsCenter())
            {
                return "Floating platforms must be built in the center of a terrain cell";
            }
            if (IsTooCloseToRegionEdge(center))
            {
                return "Floating platforms can't be built this close to the edge of the region";
            }
            var limitError = ValidatePlayerLimit();
            if (limitError != null)
            {
                return limitError;
            }
            var mainWaterLevel = TerrainChunks.GetWaterLevelInt(center.ParentLargeTile);
            foreach (var (coord, type) in footprint)
            {
                if (type == FootprintType.Perimeter)
                {
                    continue;
                }
                var cells = coord.IsCorner ? new[] { coord.TerrainCoordinates().Item1, coord.TerrainCoordinates().Item2, coord.TerrainCoordinates().Item3 } : new[] { coord.ParentLargeTile };
                foreach (var cell in cells)
                {
                    var error = ValidateCell(cell);
                    if (error != null)
                    {
                        return error;
                    }
                    if (TerrainChunks.GetWaterLevelInt(cell) != mainWaterLevel)
                    {
                        return "Can only build on a flat water surface";
                    }
                }
            }
            return null;
        }
    }
}
