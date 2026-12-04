using WorldMapClient.Source.Lib.Utils;

namespace BitCraft.Spacetime
{
    public partial class TerrainChunkState
    {
        public const int Height = 32;
        public const int Width = 32;

        // TODO: We're assuming the world is square. We might want to revisit in the future.
        private static int _worldSideSize;
        private static int WorldSideSize
        {
            get
            {
                if (_worldSideSize <= 0)
                {
                    _worldSideSize = (short)Math.Ceiling(Math.Sqrt(ExplorationChunksState.TotalChunks));
                }

                return _worldSideSize;
            }
        }
        public static int MaxNumChunkHeight => WorldSideSize;
        public static int MaxNumChunkWidth => WorldSideSize;
        
        public static IEnumerable<TerrainChunkState> Enumerator =>
            SpacetimeService.Connections.Values.SelectMany(a => a?.Db.TerrainChunkState.Iter() ?? Array.Empty<TerrainChunkState>());

        public delegate void ElevationChangeEventHandler(TerrainChunkState oldValue, TerrainChunkState newValue, EventContext dbEvent, LargeHexTile changedLargeHexTile);
        public static event ElevationChangeEventHandler OnElevationChanged;

        static TerrainChunkState()
        {
            foreach (var connectionInfo in SpacetimeService.Connections)
            {
                if (connectionInfo.Value == null) continue;
                connectionInfo.Value.Db.TerrainChunkState.OnUpdate += DetectElevationChangesAndInvokeEvent;
            }
        }

        public bool IsOcean => WaterBodyTypes.All(a=>a is (byte)SurfaceType.Ocean or (byte)SurfaceType.OceanBiome);

        public static bool TryGet(int x, int z, uint dimension, out TerrainChunkState result)
        {
            result = Get(x, z, dimension);
            return result != null;
        }

        public static bool TryGet(ChunkCoordinates coord, out TerrainChunkState result)
        {
            return TryGet(coord.X, coord.Z, coord.Dimension, out result);
        }

        public static TerrainChunkState Get(ChunkCoordinates coords)
        {
            return Get(coords.X, coords.Z, coords.Dimension);
        }
        
        public static TerrainChunkState Get(int x, int z, uint dimension)
        {
            var chunkCoordinates = new ChunkCoordinates((short)x, (short)z, dimension);
            var chunkIndex = CalculateChunkIndex(chunkCoordinates);
            return Get(chunkIndex)!;
        }
        
        public static bool TryGet(ulong chunkIndex, out TerrainChunkState result)
        {
            result = Get(chunkIndex);
            return result != null;
        }
        
        public static TerrainChunkState Get(ulong chunkIndex)
        {
            return SpacetimeService.Connections.Values.Select(a => a?.Db.TerrainChunkState.ChunkIndex.Find(chunkIndex))
                                   .FirstOrDefault(a => a != null);
        }

        public static ulong CalculateChunkIndex(ChunkCoordinates coords)
        {
            return ((ulong)coords.Dimension - 1) * 1000000 + (ulong)coords.Z * 1000 + (ulong)coords.X + 1; // 1000 is over the maximum chunk size and will skip a table access at runtime
        }

        public static ChunkCoordinates ChunkCoordinatesFromChunkIndex(ulong chunkIndex)
        {
            chunkIndex--;
            ulong dimension = chunkIndex / 1000000 + 1;
            ulong z = (chunkIndex - (dimension - 1) * 1000000) / 1000;
            ulong x = chunkIndex - (dimension - 1) * 1000000 - z * 1000;
            var coord = new ChunkCoordinates()
            {
                Dimension = (uint)dimension,
                X = (short)x,
                Z = (short)z
            };
            return coord;
        }

        public int GetIndex(OffsetCoordinates offset)
        {
            return GetIndex(offset.X, offset.Z);
        }

        public int GetIndex(LargeHexTile offset)
        {
            return GetIndex(offset.Coordinates.ToOffsetCoordinates());
        }

        public int GetIndex(int x, int z)
        {
            var localX = Math.Max(x, 0) % Width;
            var localZ = Math.Max(z, 0) % Height;
            var index = localZ * Width + localX;
            return index;
        }

        // Returns the highest between water level and ground level
        public static float? GetSurfaceElevation(SmallHexTile coord)
        {
            if (TryGet(coord.ChunkCoordinates, out var terrainChunk))
            {
                var tileIndex = terrainChunk.GetIndex(coord.ParentLargeTile);
                var groundLevel = terrainChunk.GetElevation(tileIndex);
                var waterLevel = terrainChunk.GetWaterLevel(tileIndex);
                return Math.Max(groundLevel, waterLevel);
            }
            return null;
        }

        // Returns the highest between water level and ground level
        public static float? GetSurfaceElevation(LargeHexTile coord)
        {
            if (TryGet(coord.ChunkCoordinates, out var terrainChunk))
            {
                var tileIndex = terrainChunk.GetIndex(coord);
                var groundLevel = terrainChunk.GetElevation(tileIndex);
                var waterLevel = terrainChunk.GetWaterLevel(tileIndex);
                return Math.Max(groundLevel, waterLevel);
            }
            return null;
        }

        public short GetElevation(LargeHexTile tile)
        {
            var index = GetIndex(tile);
            return GetElevation(index);
        }

        public short GetElevation(OffsetCoordinates offset)
        {
            var index = GetIndex(offset);
            return GetElevation(index);
        }

        public short GetElevation(int index)
        {
            return Elevations[index];
        }

        public (short elevation, short waterLevel) GetElevationAndWaterLevel(LargeHexTile coord)
        {
            int index = GetIndex(coord);
            return (GetElevation(index), GetWaterLevelShort(index));
        }

        public short GetOriginalElevation(OffsetCoordinates offset)
        {
            var index = GetIndex(offset);
            return GetOriginalElevation(index);
        }

        public short GetOriginalElevation(int index)
        {
            return OriginalElevations[index];
        }

        public IEnumerable<LargeHexTile> GetAllCoordinates()
        {
            for (var i = 0; i < Width * Height; i++)
            {
                var x = ChunkX * Width + i % Width;
                var z = ChunkZ * Height + i / Width;

                yield return new LargeHexTile(new OffsetCoordinates(x, z, Dimension));
            }
        }

        public IEnumerable<LargeHexTile> GetLocalCoordinates()
        {
            for (var i = 0; i < Width * Height; i++)
            {
                var x = i % Width;
                var z = i / Width;

                yield return new LargeHexTile(new OffsetCoordinates(x, z, Dimension));
            }
        }
        
        public SurfaceType GetWaterBodyType(int index)
        {
            if (GetWaterDepthInt(index) <= 0)
            {
                return SurfaceType.Ground;
            }
            return (SurfaceType)WaterBodyTypes[index];
        }

        /// <summary>
        /// You sohuld use GetWaterLevel for anything visual as it accounts for visual offset
        /// </summary>
        /// <param name="index"></param>
        /// <returns></returns>
        public int GetWaterLevelInt(int index)
        {
            return WaterLevels[index];
        }

        /// <summary>
        /// You sohuld use GetWaterLevel for anything visual as it accounts for visual offset
        /// </summary>
        /// <param name="index"></param>
        /// <returns></returns>
        public short GetWaterLevelShort(int index)
        {
            return WaterLevels[index];
        }

        public float GetWaterLevel(int index)
        {
            return GetWaterLevelInt(index) + TerrainChunks.WATER_VISUAL_OFFSET;
        }

        public int GetWaterDepthInt(int index)
        {
            return Math.Max(0, WaterLevels[index] - Elevations[index]);
        }

        public int GetBiomeDensity(int index)
        {
            var biomeDensity = BiomeDensity[index];

            return (int)biomeDensity;
        }

        public int GetBiomeDensity(OffsetCoordinates offset)
        {
            var index = GetIndex(offset);
            return GetBiomeDensity(index);
        }

        public bool IsSubmerged(OffsetCoordinates offset)
        {
            var index = GetIndex(offset);
            return IsSubmerged(index);
        }

        public bool IsSubmerged(int index)
        {
            return GetWaterLevelInt(index) > GetElevation(index);
        }

        public Biome GetBiome(OffsetCoordinates offset)
        {
            var index = GetIndex(offset);
            return GetBiome(index);
        }

        public uint GetBiomes(OffsetCoordinates offset)
        {
            var index = GetIndex(offset);
            return GetBiomes(index);
        }

        public uint GetBiomes(int index)
        {
            var biomes = Biomes[index];
            return biomes;
        }

        public Biome GetBiome(int index)
        {
            var biomes = Biomes[index];
            return (Biome)(biomes & 0xFF);
        }

        private static void DetectElevationChangesAndInvokeEvent(EventContext dbEvent, TerrainChunkState oldValue, TerrainChunkState newValue)
        {
            for (var i = 0; i < Width * Height; i++)
            {
                if (oldValue.GetElevation(i) != newValue.GetElevation(i))
                {
                    var x = oldValue.ChunkX * Width + i % Width;
                    var z = oldValue.ChunkZ * Height + i / Width;
                    var offsetCoordinates = new OffsetCoordinates(x, z, oldValue.Dimension);
                    OnElevationChanged?.Invoke(oldValue, newValue, dbEvent, new LargeHexTile(offsetCoordinates));

                    //Blueprints can change more than one tile in a single transaction
                    //break; //Should remove this whenever we can change more than 1 tile at once
                }
            }
        }
        
        public bool TryGetTerrainCellBiomePercentage(LargeHexTile coordinates, Biome biome, out float biomePercentage)
        {
            biomePercentage = 0f;
            
            var index = GetIndex(coordinates.ToOffsetCoordinates());
            var biomes = GetBiomes(index);
            var biomeDensity = GetBiomeDensity(index);

            //Inverses the encoding that's done during world-gen
            for (var i = 0; i < 4; i++)
            {
                var biomeIndex = (biomes >> i * 8) & 0xFF;
                if (biomeIndex != (int)biome)
                {
                    continue;
                }

                biomePercentage = ((biomeDensity >> i * 8) & 0xFF) / 128f;
                break;
            }

            return true;
        }

        public bool IsSubmerged(LargeHexTile largeHexTile)
        {
            return IsSubmerged(GetIndex(largeHexTile));
        }
    }

    public static class TerrainChunks
    {
        public const int MIN_SWIM_DEPTH = 5;    // from player.cs
        public const float WATER_VISUAL_OFFSET = -0.5f; // from hexterrain.cs

        public static int GetElevation(SmallHexTile coordinates)
        {
            return GetElevation(coordinates.ParentLargeTile);
        }

        public static int GetElevation(LargeHexTile coordinates)
        {
            var chunk = GetTerrainChunk(coordinates);
            var y = chunk?.GetElevation(coordinates.ToOffsetCoordinates()) ?? 0;
            return y;
        }

        public static bool ElevationAndWaterLevel(LargeHexTile coord, out int elevation, out float waterLevel)
        {
            if (!TerrainChunkState.TryGet(coord.ChunkCoordinates, out var terrainChunk))
            {
                elevation = 0;
                waterLevel = 0f;
                return false;
            }

            var tileIndex = terrainChunk.GetIndex(coord);
            elevation = terrainChunk.GetElevation(tileIndex);
            waterLevel = terrainChunk.GetWaterLevel(tileIndex);
            return true;
        }

        public static bool ElevationAndWaterLevelInt(LargeHexTile coord, out int elevation, out int waterLevel)
        {
            if (!TerrainChunkState.TryGet(coord.ChunkCoordinates, out var terrainChunk))
            {
                elevation = 0;
                waterLevel = 0;
                return false;
            }

            var tileIndex = terrainChunk.GetIndex(coord);
            elevation = terrainChunk.GetElevation(tileIndex);
            waterLevel = terrainChunk.GetWaterLevelInt(tileIndex);
            return true;
        }

        public static (short elevation, short waterLevel) GetElevationAndWaterLevelShort(LargeHexTile coord)
        {
            if (!TerrainChunkState.TryGet(coord.ChunkCoordinates, out var terrainChunk))
            {
                return (0, 0);
            }

            var tileIndex = terrainChunk.GetIndex(coord);
            var elevation = terrainChunk.GetElevation(tileIndex);
            var waterLevel = terrainChunk.GetWaterLevelShort(tileIndex);
            return (elevation, waterLevel);
        }

        public static int GetBiomeDensity(LargeHexTile coordinates)
        {
            var chunk = GetTerrainChunk(coordinates);
            var y = (int)Math.Round((float)(chunk?.GetBiomeDensity(coordinates.ToOffsetCoordinates()) ?? 0));
            return y;
        }


        public static bool TryGetElevation(HexCoordinates coordinates, out int elevation)
        {
            return TryGetElevation((LargeHexTile)coordinates, out elevation);
        }

        public static bool TryGetElevation(LargeHexTile coordinates, out int elevation)
        {
            var chunk = GetTerrainChunk(coordinates);
            if (chunk == null)
            {
                elevation = 0;
                return false;
            }
            elevation = chunk.GetElevation(coordinates.ToOffsetCoordinates());
            return true;
        }

        public static bool TryGetOriginalElevation(LargeHexTile coordinates, out short elevation)
        {
            var chunk = GetTerrainChunk(coordinates);
            if (chunk == null)
            {
                elevation = 0;
                return false;
            }

            elevation = chunk.GetOriginalElevation(coordinates.ToOffsetCoordinates());
            return true;
        }

        public static TerrainChunkState GetTerrainChunk(LargeHexTile coordinates)
        {
            return GetTerrainChunk(ChunkCoordinates.FromLargeHexTile(coordinates));
        }

        public static TerrainChunkState GetTerrainChunk(ChunkCoordinates coordinates)
        {
            return TerrainChunkState.Get(coordinates);
        }

        public static bool IsCellSubmerged(LargeHexTile coordinates)
        {
            var terrainChunk = GetTerrainChunk(coordinates);
            return terrainChunk?.IsSubmerged(coordinates.ToOffsetCoordinates()) ?? true;
        }

        public static bool IsCellPartiallyUnsubmerged(SmallHexTile coordinates)
        {
            if (coordinates.IsCorner)
            {
                var tc = coordinates.TerrainCoordinates();
                return !IsCellSubmerged(tc.Item1) || !IsCellSubmerged(tc.Item2) || !IsCellSubmerged(tc.Item3);
            }
            else
            {
                return !IsCellSubmerged(coordinates.ParentLargeTile);
            }
        }

        public static bool IsCellSubmergedOrPartiallySubmerged(SmallHexTile coordinates)
        {
            if (coordinates.IsCorner)
            {
                var tc = coordinates.TerrainCoordinates();
                return IsCellSubmerged(tc.Item1) || IsCellSubmerged(tc.Item2) || IsCellSubmerged(tc.Item3);
            }
            else
            {
                return IsCellSubmerged(coordinates.ParentLargeTile);
            }
        }

        public static bool ShouldSwimOnTile(LargeHexTile coordinates)
        {
            return GetWaterDepthInt(coordinates) >= MIN_SWIM_DEPTH;
        }

        public static bool TryGetIsCellSubmerged(LargeHexTile coordinates, out bool isSubmerged)
        {
            var terrainChunk = GetTerrainChunk(coordinates);
            isSubmerged = terrainChunk?.IsSubmerged(coordinates.ToOffsetCoordinates()) ?? true;
            return terrainChunk != null;
        }

        /// <summary>
        /// You sohuld use GetWaterLevel for anything visual as it accounts for visual offset
        /// </summary>
        /// <param name="coordinates"></param>
        /// <returns></returns>
        public static int GetWaterLevelInt(LargeHexTile coordinates)
        {
            var terrainChunk = GetTerrainChunk(coordinates);
            if (terrainChunk == null)
            {
                return -1;
            }
            int index = terrainChunk.GetIndex(coordinates);
            return terrainChunk.GetWaterLevelInt(index);
        }

        public static int GetWaterDepthInt(LargeHexTile coordinates)
        {
            var terrainChunk = GetTerrainChunk(coordinates);
            if (terrainChunk == null)
            {
                return -1;
            }
            int index = terrainChunk.GetIndex(coordinates);
            return terrainChunk.GetWaterDepthInt(index);
        }

        public static float GetWaterLevel(LargeHexTile coordinates)
        {
            var terrainChunk = GetTerrainChunk(coordinates);
            if (terrainChunk == null)
            {
                return -1;
            }
            int index = terrainChunk.GetIndex(coordinates);
            return terrainChunk.GetWaterLevel(index);
        }

        public static bool TryGetTerrainCellBiome(LargeHexTile coordinates, out Biome biome)
        {
            var terrainChunk = GetTerrainChunk(coordinates);
            biome = terrainChunk?.GetBiome(coordinates.ToOffsetCoordinates()) ?? Biome.BreezyPlains;
            return terrainChunk != null;
        }

        public static bool TryGetTerrainCellBiomes(LargeHexTile coordinates, out uint biomes)
        {
            var terrainChunk = GetTerrainChunk(coordinates);
            biomes = terrainChunk?.GetBiomes(coordinates.ToOffsetCoordinates()) ?? 0;
            return terrainChunk != null;
        }

        public static int PlayerSurfaceElevationInt(int elevation, int waterLevel)
        {
            var waterDepth = waterLevel - elevation;
            if (waterDepth >= MIN_SWIM_DEPTH)
            {
                return waterLevel;
            }
            return elevation;
        }

        /// <summary>
        /// You sohuld use PlayerSurfaceElevation for anything visual as it accounts for visual offset.
        /// Returns elevation that player should walk/swim on. Takes care of all elevation vs water level checks
        /// </summary>
        /// <param name="coordinates"></param>
        /// <returns></returns>
        public static int PlayerSurfaceElevationInt(LargeHexTile coordinates)
        {
            var terrainChunk = GetTerrainChunk(coordinates);
            if (terrainChunk == null)
            {
                return -1;
            }

            var index = terrainChunk.GetIndex(coordinates);
            var elevation = terrainChunk.GetElevation(index);
            var waterLevel = terrainChunk.GetWaterLevelInt(index);

            return PlayerSurfaceElevationInt(elevation, waterLevel);
        }

        /// <summary>
        /// Returns elevation that player should walk/swim on. Takes care of all elevation vs water level checks
        /// </summary>
        /// <param name="coordinates"></param>
        /// <returns></returns>
        public static float PlayerSurfaceElevation(LargeHexTile coordinates)
        {
            var terrainChunk = GetTerrainChunk(coordinates);
            if (terrainChunk == null)
            {
                return -1;
            }

            var index = terrainChunk.GetIndex(coordinates);
            var elevation = terrainChunk.GetElevation(index);
            var waterLevel = terrainChunk.GetWaterLevelInt(index);

            var waterDepth = waterLevel - elevation;
            if (waterDepth >= MIN_SWIM_DEPTH)
            {
                return waterLevel + WATER_VISUAL_OFFSET;
            }
            return elevation;
        }

        /// <summary>
        /// Returns elevation that player should walk/swim on. Takes care of all elevation vs water level checks
        /// </summary>
        /// <param name="coordinates"></param>
        /// <returns></returns>
        public static Vector3 PlayerSurfacePosition(FloatHexTile coordinates)
        {
            var elevation = PlayerSurfaceElevation(coordinates.ParentLargeTile);
            var position = coordinates.ToCenterPosition(elevation);
            return position;
        }

        public static Vector3 Position(SmallHexTile coordinates)
        {
            var coord = coordinates.ParentLargeTile;
            var terrainChunk = GetTerrainChunk(coord);
            if (terrainChunk != null)
            {
                int index = terrainChunk.GetIndex(coord);
                var elevation = Math.Max(terrainChunk.GetWaterLevel(index), terrainChunk.GetElevation(index));
                var position = coordinates.ToCenterPosition(elevation);
                return position;
            }
            
            return Vector3.zero;
        }

        /// <summary>
        /// Returns the world position of the highest point of a SmallHexTile, handling corner tiles correctly. Slower than calling Position(), so if
        /// you're guaranteed that it's not a corner, use that instead.
        /// </summary>
        public static Vector3 CornerTilePositionMax(SmallHexTile coordinates)
        {
            if (!coordinates.IsCorner)
            {
                return Position(coordinates);
            }

            var allLevels = coordinates.TerrainElevationAndWaterLevel();
            var elevation = Util.Max(allLevels.Item1.elevation, allLevels.Item1.waterLevel,
                allLevels.Item2.elevation, allLevels.Item2.waterLevel,
                allLevels.Item3.elevation, allLevels.Item3.waterLevel);

            return coordinates.ToCenterPosition(elevation);
        }

        public static Vector3 Position(LargeHexTile coordinates)
        {
            var terrainChunk = GetTerrainChunk(coordinates);
            if (terrainChunk != null)
            {
                int index = terrainChunk.GetIndex(coordinates);
                var elevation = Math.Max(terrainChunk.GetWaterLevel(index), terrainChunk.GetElevation(index));
                var position = coordinates.ToCenterPosition(elevation);
                return position;
            }
            
            return Vector3.zero;
        }

        public static Vector3? PositionOrNull(FloatHexTile coordinates)
        {
            var coord = coordinates.ParentLargeTile;
            var terrainChunk = GetTerrainChunk(coord);
            if (terrainChunk == null)
            {
                return null;
            }
            int index = terrainChunk.GetIndex(coord);
            var elevation = Math.Max(terrainChunk.GetWaterLevel(index), terrainChunk.GetElevation(index));
            var position = coordinates.ToCenterPosition(elevation);
            return position;
        }

        public static Vector3 Position(FloatHexTile coordinates, bool useWaterLevel)
        {
            var position = coordinates.ToCenterPosition();
            position.y = useWaterLevel ? HexTerrainUtil.GetElevationOrWaterLevel(position) : HexTerrainUtil.GetElevation(position);
            return position;
        }
    }

}