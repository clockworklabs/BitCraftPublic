using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using BitCraft.WorldGeneration_4_0;
using UnityEngine;
using Unity.Entities.UniversalDelegates;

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
                    _worldSideSize = (short)Mathf.CeilToInt(Mathf.Sqrt(ExplorationChunksStateV2.TotalChunks));
                }

                return _worldSideSize;
            }
        }
        public static int MaxNumChunkHeight => WorldSideSize;
        public static int MaxNumChunkWidth => WorldSideSize;

        public delegate void ElevationChangeEventHandler(TerrainChunkState oldValue, TerrainChunkState newValue, EventContext dbEvent, LargeHexTile changedLargeHexTile);
        public static event ElevationChangeEventHandler ElevationChanged;

        public static void SubscribeToDatabase()
        {
            SpacetimeService.conn.Db.TerrainChunkState.OnUpdate += OnUpdate;
        }

        private static void OnUpdate(EventContext dbEvent, TerrainChunkState oldVal, TerrainChunkState newVal)
        {
            DetectElevationChangesAndInvokeEvent(dbEvent, oldVal, newVal);
        }


        public static TerrainChunkState Get(int x, int z, uint dimension)
        {
            var chunkCoordinates = new ChunkCoordinates((short)x, (short)z, dimension);
            return SpacetimeService.conn.Db.TerrainChunkState.ChunkIndex.Find(CalculateChunkIndex(chunkCoordinates));
        }
        public static TerrainChunkState Get(ChunkCoordinates coords)
        {
            return Get(coords.X, coords.Z, coords.Dimension);
        }

        public static bool TryGet(int x, int z, uint dimension, out TerrainChunkState result)
        {
            result = Get(x, z, dimension);
            return result != null;
        }

        public static bool TryGet(ChunkCoordinates coord, out TerrainChunkState result)
        {
            return TryGet(coord.X, coord.Z, coord.Dimension, out result);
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

        public ChunkCoordinates Coordinates => new ChunkCoordinates((short)ChunkX, (short)ChunkZ, Dimension);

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
            var localX = Mathf.Max(x, 0) % Width;
            var localZ = Mathf.Max(z, 0) % Height;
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
                return Mathf.Max(groundLevel, waterLevel);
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
                return Mathf.Max(groundLevel, waterLevel);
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
            return GetWaterLevelInt(index) + BitCraft.HexTerrain.WATER_VISUAL_OFFSET;
        }

        public int GetWaterDepthInt(int index)
        {
            return Mathf.Max(0, WaterLevels[index] - Elevations[index]);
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

        private static string Filename(ChunkCoordinates coordinates)
        {
            return $"{BitCraft.Config.MapFilesPrefix}_terrain_chunk_{coordinates.Dimension}_{coordinates.X}_{coordinates.Z}";
        }

        public static void WriteToFile(TerrainChunkState chunkEntity)
        {
            var filename = Filename(new ChunkCoordinates((short)chunkEntity.ChunkX, (short)chunkEntity.ChunkZ, chunkEntity.Dimension));
            FileManager.Shared.Save(filename, Encode(chunkEntity));
        }

        public static TerrainChunkState ReadFromFile(ChunkCoordinates coordinates)
        {
            var filename = Filename(coordinates);
            if (!FileManager.Shared.Exists(filename))
            {
                return null;
            }

            var data = FileManager.Shared.ReadAllBytes(filename);
            if (data == null)
            {
                return null;
            }
            try
            {
                var terrainChunk = Decode(data);
                terrainChunk.ChunkX = coordinates.X;
                terrainChunk.ChunkZ = coordinates.Z;
                return terrainChunk;
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to read chunk {coordinates} from file (filename '{filename}').\r\n{e.Message}\r\n{e.StackTrace}");
                return null;
            }
        }

        private static byte[] Encode(TerrainChunkState tc)
        {
            MemoryStream ms = new MemoryStream(20480);
            BinaryWriter bw = new BinaryWriter(ms);

            //These methods are here to enforce type safety
            void writeShort(BinaryWriter _bw, short val) => bw.Write(val);
            void writeByte(BinaryWriter _bw, byte val) => bw.Write(val);
            void writeInt(BinaryWriter _bw, int val) => _bw.Write(val);
            void writeUint(BinaryWriter _bw, uint val) => _bw.Write(val);
            void writeUlong(BinaryWriter _bw, ulong val) => _bw.Write(val);
            void writeByteArray(BinaryWriter _bw, byte[] val) => _bw.Write(val);
            void writeIntList(BinaryWriter _bw, List<int> val)
            {
                for (int i = 0; i < val.Count; i++)
                {
                    writeInt(_bw, val[i]);
                }
            }
            void writeByteList(BinaryWriter _bw, List<byte> val)
            {
                for (int i = 0; i < val.Count; i++)
                {
                    writeByte(_bw, val[i]);
                }
            }
            void writeShortList(BinaryWriter _bw, List<short> val)
            {
                for (int i = 0; i < val.Count; i++)
                {
                    writeShort(_bw, val[i]);
                }
            }
            void writeUintList(BinaryWriter _bw, List<uint> val)
            {
                for (int i = 0; i < val.Count; i++)
                {
                    writeUint(_bw, val[i]);
                }
            }

            writeUlong(bw, tc.ChunkIndex);
            writeInt(bw, tc.ChunkX);
            writeInt(bw, tc.ChunkZ);
            writeUint(bw, tc.Dimension);
            writeUintList(bw, tc.Biomes);
            writeShortList(bw, tc.Elevations);
            writeShortList(bw, tc.WaterLevels);
            writeByteList(bw, tc.ZoningTypes);
            writeShortList(bw, tc.OriginalElevations);
            writeUintList(bw, tc.BiomeDensity);

            return ms.ToArray();
        }

        private static TerrainChunkState Decode(byte[] arr)
        {
            MemoryStream ms = new MemoryStream(arr);
            BinaryReader br = new BinaryReader(ms);
            const int BUFFER_SIZE = Width * Height;

            //Helper methods
            byte[] readByteArr(BinaryReader _br)
            {
                byte[] b = new byte[BUFFER_SIZE];
                _br.Read(b, 0, BUFFER_SIZE);
                return b;
            }
            List<byte> readByteList(BinaryReader _br)
            {
                List<byte> b = new List<byte>(BUFFER_SIZE);
                for (int i = 0; i < BUFFER_SIZE; i++)
                {
                    b.Add(_br.ReadByte());
                }
                return b;
            }
            List<short> readShortList(BinaryReader _br)
            {
                List<short> r = new List<short>(BUFFER_SIZE);
                for (int i = 0; i < BUFFER_SIZE; i++)
                {
                    r.Add(_br.ReadInt16());
                }
                return r;
            }
            List<int> readIntList(BinaryReader _br)
            {
                List<int> r = new List<int>(BUFFER_SIZE);
                for (int i = 0; i < BUFFER_SIZE; i++)
                {
                    r.Add(_br.ReadInt32());
                }
                return r;
            }
            List<uint> readUintList(BinaryReader _br)
            {
                List<uint> r = new List<uint>(BUFFER_SIZE);
                for (int i = 0; i < BUFFER_SIZE; i++)
                {
                    r.Add(_br.ReadUInt32());
                }
                return r;
            }

            try
            {
                TerrainChunkState tc = new TerrainChunkState();
                tc.ChunkIndex = br.ReadUInt64();
                tc.ChunkX = br.ReadInt32();
                tc.ChunkZ = br.ReadInt32();
                tc.Dimension = br.ReadUInt32();
                tc.Biomes = readUintList(br);
                tc.Elevations = readShortList(br);
                tc.WaterLevels = readShortList(br);
                tc.ZoningTypes = readByteList(br);
                tc.OriginalElevations = readShortList(br);
                tc.BiomeDensity = readUintList(br);

                return tc;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return null;
            }
        }

        private static void DetectElevationChangesAndInvokeEvent(EventContext dbEvent, TerrainChunkState oldValue, TerrainChunkState newValue)
        {
            if (ElevationChanged == null)
            {
                return;
            }

            for (var i = 0; i < Width * Height; i++)
            {
                if (oldValue.GetElevation(i) != newValue.GetElevation(i))
                {
                    var x = oldValue.ChunkX * Width + i % Width;
                    var z = oldValue.ChunkZ * Height + i / Width;
                    var offsetCoordinates = new OffsetCoordinates(x, z, oldValue.Dimension);
                    ElevationChanged.Invoke(oldValue, newValue, dbEvent, new LargeHexTile(offsetCoordinates));

                    //Blueprints can change more than one tile in a single transaction
                    //break; //Should remove this whenever we can change more than 1 tile at once
                }
            }
        }
    }

    public static class TerrainChunks
    {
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
            var y = UnityEngine.Mathf.RoundToInt(chunk?.GetBiomeDensity(coordinates.ToOffsetCoordinates()) ?? 0);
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
            return GetWaterDepthInt(coordinates) >= Player.MIN_SWIM_DEPTH;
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

        public static SurfaceType GetSurfaceType(LargeHexTile coordinates)
        {
            var terrainChunk = GetTerrainChunk(coordinates);
            if (terrainChunk == null)
            {
                return SurfaceType.Ground;
            }
            int index = terrainChunk.GetIndex(coordinates);
            return terrainChunk.GetWaterBodyType(index);
        }

        public static bool TryGetBiome(LargeHexTile coordinates, out Biome biome)
        {
            var terrainChunk = GetTerrainChunk(coordinates);
            biome = terrainChunk?.GetBiome(coordinates.ToOffsetCoordinates()) ?? Biome.BreezyPlains;
            return terrainChunk != null;
        }

        public static bool TryGetBiomes(LargeHexTile coordinates, out uint biomes)
        {
            var terrainChunk = GetTerrainChunk(coordinates);
            biomes = terrainChunk?.GetBiomes(coordinates.ToOffsetCoordinates()) ?? 0;
            return terrainChunk != null;
        }

        public static bool TryGetBiomePercentage(LargeHexTile coordinates, Biome biome, out float biomePercentage)
        {
            biomePercentage = 0f;

            var terrainChunk = GetTerrainChunk(coordinates);
            if (terrainChunk == null)
            {
                return false;
            }

            var index = terrainChunk.GetIndex(coordinates.ToOffsetCoordinates());
            var biomes = terrainChunk.GetBiomes(index);
            var biomeDensity = terrainChunk.GetBiomeDensity(index);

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

        public static int PlayerSurfaceElevationInt(int elevation, int waterLevel)
        {
            var waterDepth = waterLevel - elevation;
            if (waterDepth >= Player.MIN_SWIM_DEPTH)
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
            // Visual surface only: integer elevation and pathfinding retain the gameplay terrain offset.
            if (FloatingPlatforms.IsPlatformCell(coordinates))
            {
                return GetWaterLevelInt(coordinates);
            }
            var terrainChunk = GetTerrainChunk(coordinates);
            if (terrainChunk == null)
            {
                return -1;
            }

            var index = terrainChunk.GetIndex(coordinates);
            var elevation = terrainChunk.GetElevation(index);
            var waterLevel = terrainChunk.GetWaterLevelInt(index);

            var waterDepth = waterLevel - elevation;
            if (waterDepth >= Player.MIN_SWIM_DEPTH)
            {
                return waterLevel + BitCraft.HexTerrain.WATER_VISUAL_OFFSET;
            }
            return elevation;
        }

        /// <summary>
        /// Returns elevation that player should walk/swim on. Takes care of all elevation vs water level checks
        /// </summary>
        /// <param name="coordinates"></param>
        /// <returns></returns>
        public static UnityEngine.Vector3 PlayerSurfacePosition(FloatHexTile coordinates)
        {
            var elevation = PlayerSurfaceElevation(coordinates.ParentLargeTile);
            var position = coordinates.ToCenterPosition(elevation);
            return position;
        }

        public static UnityEngine.Vector3 Position(SmallHexTile coordinates)
        {
            var coord = coordinates.ParentLargeTile;
            var terrainChunk = GetTerrainChunk(coord);
            int index = terrainChunk.GetIndex(coord);
            var elevation = Math.Max(terrainChunk.GetWaterLevel(index), terrainChunk.GetElevation(index));
            var position = coordinates.ToCenterPosition(elevation);
            return position;
        }

        /// <summary>
        /// Returns the world position of the highest point of a SmallHexTile, handling corner tiles correctly. Slower than calling Position(), so if
        /// you're guaranteed that it's not a corner, use that instead.
        /// </summary>
        public static UnityEngine.Vector3 CornerTilePositionMax(SmallHexTile coordinates)
        {
            if (!coordinates.IsCorner)
            {
                return Position(coordinates);
            }

            var allLevels = coordinates.TerrainElevationAndWaterLevel();
            var elevation = Mathf.Max(allLevels.Item1.elevation, allLevels.Item1.waterLevel,
                allLevels.Item2.elevation, allLevels.Item2.waterLevel,
                allLevels.Item3.elevation, allLevels.Item3.waterLevel);

            return coordinates.ToCenterPosition(elevation);
        }

        public static UnityEngine.Vector3 Position(LargeHexTile coordinates)
        {
            var terrainChunk = GetTerrainChunk(coordinates);
            int index = terrainChunk.GetIndex(coordinates);
            var elevation = Math.Max(terrainChunk.GetWaterLevel(index), terrainChunk.GetElevation(index));
            var position = coordinates.ToCenterPosition(elevation);
            return position;
        }

        public static bool TryGetPosition(LargeHexTile coordinates, out UnityEngine.Vector3 position)
        {
            var terrainChunk = GetTerrainChunk(coordinates);
            if (terrainChunk == null)
            {
                position = default;
                return false;
            }

            int index = terrainChunk.GetIndex(coordinates);
            var elevation = Math.Max(terrainChunk.GetWaterLevel(index), terrainChunk.GetElevation(index));
            position = coordinates.ToCenterPosition(elevation);
            return true;
        }

        public static UnityEngine.Vector3? PositionOrNull(FloatHexTile coordinates)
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

        public static UnityEngine.Vector3 Position(FloatHexTile coordinates, bool useWaterLevel)
        {
            var position = coordinates.ToCenterPosition();
            position.y = useWaterLevel ? HexTerrainUtil.GetElevationOrWaterLevel(position) : HexTerrainUtil.GetElevation(position);
            return position;
        }

        public static OffsetCoordinates GetMinLargeTileCoordsInRegion()
        {
            var region = WorldRegionState.Region;
            var x = region.RegionMinChunkX * TerrainChunkState.Width;
            var z = region.RegionMinChunkZ * TerrainChunkState.Height;
            return new OffsetCoordinates(x, z, Dimensions.OVERWORLD);
        }

        public static OffsetCoordinates GetMaxLargeTileCoordsInRegion()
        {
            var region = WorldRegionState.Region;
            var x = region.RegionMaxChunkX * WorldDefinition.TerrainChunkWidth + WorldDefinition.TerrainChunkWidth - 1;
            var z = region.RegionMaxChunkZ * WorldDefinition.TerrainChunkHeight + WorldDefinition.TerrainChunkWidth - 1;
            return new OffsetCoordinates(x, z, Dimensions.OVERWORLD);
        }
    }

}
