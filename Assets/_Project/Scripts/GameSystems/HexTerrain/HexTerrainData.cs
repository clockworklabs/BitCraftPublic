using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using BitCraft.Spacetime;
using Unity.Collections;
using UnityEngine.Experimental.Rendering;

namespace BitCraft.Tools
{
    public class HexTerrainData : ScriptableObject
    {
        public event Action OnElevationChange;
        public event Action OnLayersDataChange;
        public event Action OnEntitiesDataChange;

        [SerializeField]
        private RenderTexture _heightMap;
        public RenderTexture HeightMap => _heightMap;
        private NativeArray<short> HeightMapData;

        [SerializeField]
        private RenderTexture _waterHeightMap;
        public RenderTexture WaterHeightMap => _waterHeightMap;
        private NativeArray<short> WaterHeightMapData;

        [SerializeField]
        private RenderTexture _layersMap;
        public RenderTexture LayersMap => _layersMap;
        private NativeArray<byte> LayersMapData;

        [SerializeField]
        private HexTerrainLayer[] _layersData;
        public HexTerrainLayer[] LayersData => _layersData;

        [SerializeField]
        private HexTerrainEntityData _entityData;
        public HexTerrainEntityData EntityData => _entityData;

        [SerializeField]
        [HideInInspector]
        private short _width = 512;
        public short Width => _width;
        [SerializeField]
        [HideInInspector]
        private short _height = 512;
        public short Height => _height;

        public const short SubscribedTerrainBufferSize = 512;
        public Vector2Int SubscribedTerrainOrigin { get; private set; }
        public bool UsesSubscribedTerrain { get; private set; }
        public bool IsUpdatingSubscribedTerrain => _chunkRoutine != null || _refreshSubscribedTerrain;
        private uint _subscribedTerrainDimension;
        private bool _refreshSubscribedTerrain;
        private Coroutine _chunkRoutine;
        private SharedGameObject _chunkRoutineOwner;
        private bool _ownsMaps;
        private List<TerrainChunkState> _chunkQueue = new(25);

        private static Texture2D EditorFullTextureR8;
        private static Texture2D EditorFullTextureR16;

        //32x32
        private static NativeArray<short> ChunkHeightData;
        private static NativeArray<short> ChunkWaterData;
        private static NativeArray<byte> ChunkLayerData;
        private static Texture2D ChunkTextureR8;
        private static Texture2D ChunkTextureR16;

        public void ResetTerrainData(short width, short height)
        {
            if (_chunkRoutine != null)
            {
                if (_chunkRoutineOwner != null) _chunkRoutineOwner.StopCoroutine(_chunkRoutine);
                _chunkRoutine = null;
            }
            _chunkQueue.Clear();
            _refreshSubscribedTerrain = false;
            if (HeightMapData.IsCreated)
            {
                HeightMapData.Dispose();
                WaterHeightMapData.Dispose();
                LayersMapData.Dispose();
            }
            if (_ownsMaps)
            {
                ReleaseMap(_heightMap);
                ReleaseMap(_waterHeightMap);
                ReleaseMap(_layersMap);
            }
            UsesSubscribedTerrain = false;
            SubscribedTerrainOrigin = Vector2Int.zero;
            _ownsMaps = true;

            HeightMapData = new NativeArray<short>(width * height, Allocator.Persistent);
            _heightMap = new RenderTexture(width, height, GraphicsFormat.R16_UNorm, GraphicsFormat.None, 0)
            {
                name = "HeightMap",
                anisoLevel = 1,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            _heightMap.Create();

            // Water Height Map
            WaterHeightMapData = new NativeArray<short>(width * height, Allocator.Persistent);
            _waterHeightMap = new RenderTexture(width, height, GraphicsFormat.R16_UNorm, GraphicsFormat.None, 0)
            {
                name = "WaterHeightMap",
                anisoLevel = 1,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            _waterHeightMap.Create();

            // Layer Map
            LayersMapData = new NativeArray<byte>(width * height, Allocator.Persistent);
            _layersMap = new RenderTexture(width, height, GraphicsFormat.R8_UNorm, GraphicsFormat.None, 0)
            {
                name = "LayersMap",
                anisoLevel = 1,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            _layersMap.Create();

            // Entities
            var entityData = CreateInstance<HexTerrainEntityData>();
            entityData.name = "EntityData";

            _width = width;
            _height = height;
            _entityData = entityData;

            if (ChunkTextureR8 == null)
            {
                ChunkTextureR8 = new Texture2D(TerrainChunkState.Width, TerrainChunkState.Height, TextureFormat.R8, false, true)
                {
                    name = "HexTerrainTempR8",
                    anisoLevel = 1,
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
                ChunkTextureR16 = new Texture2D(TerrainChunkState.Width, TerrainChunkState.Height, TextureFormat.R16, false, true)
                {
                    name = "HexTerrainTempR16",
                    anisoLevel = 1,
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };

                var dataSize = TerrainChunkState.Width * TerrainChunkState.Height;
                ChunkHeightData = new NativeArray<short>(dataSize, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
                ChunkWaterData = new NativeArray<short>(dataSize, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
                ChunkLayerData = new NativeArray<byte>(dataSize, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            }
        }

        public void ResetSubscribedTerrain()
        {
#if UNITY_EDITOR
            if (Application.isPlaying)
            {
                UnityEditor.EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
                UnityEditor.EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            }
#endif
            ResetTerrainData(SubscribedTerrainBufferSize, SubscribedTerrainBufferSize);
            UsesSubscribedTerrain = true;
            ClearMaps();
            RefreshSubscribedTerrain();
        }

#if UNITY_EDITOR
        private void OnPlayModeStateChanged(UnityEditor.PlayModeStateChange state)
        {
            if (state != UnityEditor.PlayModeStateChange.ExitingPlayMode) return;

            UnityEditor.EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            if (_chunkRoutine != null && _chunkRoutineOwner != null)
                _chunkRoutineOwner.StopCoroutine(_chunkRoutine);
            _chunkRoutine = null;
            _chunkRoutineOwner = null;
            _chunkQueue.Clear();
            _refreshSubscribedTerrain = false;
            UsesSubscribedTerrain = false;

            if (HeightMapData.IsCreated) HeightMapData.Dispose();
            if (WaterHeightMapData.IsCreated) WaterHeightMapData.Dispose();
            if (LayersMapData.IsCreated) LayersMapData.Dispose();
            if (ChunkHeightData.IsCreated) ChunkHeightData.Dispose();
            if (ChunkWaterData.IsCreated) ChunkWaterData.Dispose();
            if (ChunkLayerData.IsCreated) ChunkLayerData.Dispose();

            if (ChunkTextureR8 != null) DestroyImmediate(ChunkTextureR8);
            if (ChunkTextureR16 != null) DestroyImmediate(ChunkTextureR16);
            ChunkTextureR8 = null;
            ChunkTextureR16 = null;
        }
#endif

        public void RefreshSubscribedTerrain()
        {
            if (!UsesSubscribedTerrain) return;
            _refreshSubscribedTerrain = true;
            ScheduleChunkQueue();
        }

        private static void ReleaseMap(RenderTexture map)
        {
            if (map == null) return;
#if UNITY_EDITOR
            if (UnityEditor.EditorUtility.IsPersistent(map)) return;
#endif
            map.Release();
            if (Application.isPlaying) Destroy(map);
            else DestroyImmediate(map);
        }

        public static HexTerrainData Create(short width, short height)
        {
            var instance = CreateInstance<HexTerrainData>();
            instance.ResetTerrainData(width, height);
            return instance;
        }

        public void ReportElevationChange() => OnElevationChange?.Invoke();
        public void ReportLayersDataChange() => OnLayersDataChange?.Invoke();
        public void ReportEntitiesChange() => OnEntitiesDataChange?.Invoke();

        private Vector2Int ToTextureCoords(HexCoordinates coordinates)
        {
            var offset = coordinates.ToOffsetCoordinates();
            return new Vector2Int(offset.X, offset.Z) - SubscribedTerrainOrigin;
        }

        private bool Exists(HexCoordinates coordinates)
        {
            var textureCoords = ToTextureCoords(coordinates);
            return textureCoords.x < Width && textureCoords.x >= 0 && textureCoords.y < Height && textureCoords.y >= 0;
        }

        public short GetElevation(HexCoordinates coordinates)
        {
            return GetTextureValue(coordinates, HeightMapData);
        }

        public short GetWaterLevel(HexCoordinates coordinates)
        {
            return GetTextureValue(coordinates, WaterHeightMapData);
        }

        public int GetLayerIndex(HexCoordinates coordinates)
        {
            return GetTextureValue(coordinates, LayersMapData);
        }

        private T GetTextureValue<T>(HexCoordinates coordinates, NativeArray<T> textureData) where T : struct
        {
            if (!textureData.IsCreated || (UsesSubscribedTerrain && coordinates.Dimension != _subscribedTerrainDimension))
            {
                return default;
            }

            var textureCoords = ToTextureCoords(coordinates);
            if (textureCoords.x < 0 | textureCoords.x >= Width | textureCoords.y < 0 | textureCoords.y >= Height)
            {
                return default;
            }

            var index = textureCoords.y * Width + textureCoords.x;
            return textureData[index];
        }

        public short GetElevationWaterLevelMax(HexCoordinates coordinates)
        {
            if (!HeightMapData.IsCreated || (UsesSubscribedTerrain && coordinates.Dimension != _subscribedTerrainDimension))
            {
                return default;
            }

            var textureCoords = ToTextureCoords(coordinates);
            if (textureCoords.x < 0 | textureCoords.x >= Width | textureCoords.y < 0 | textureCoords.y >= Height)
            {
                return default;
            }

            var index = textureCoords.y * Width + textureCoords.x;
            var elevation = HeightMapData[index];
            var waterLevel = WaterHeightMapData[index];
            return Math.Max(elevation, waterLevel);
        }



        #region Editor
        public void SmudgeElevation(List<(HexCoordinates, float)> coordsList)
        {
            var sum = coordsList.Sum(coords => GetElevation(coords.Item1));
            var avg = sum / coordsList.Count;

            foreach (var (coords, weight) in coordsList)
            {
                var elevation = GetElevation(coords);
                var newElevation = elevation + 0.05f * (avg - elevation);
                SetElevation(coords, weight, (short)newElevation, HeightMapData);
            }

            EditorWriteArrayToTexture(_heightMap, HeightMapData, EditorFullTextureR16);
        }

        public void FillWater(HexCoordinates coord, int depth = 1)
        {
            var elevation = GetElevation(coord) + depth;
            var queue = new List<HexCoordinates>();
            var visited = new HashSet<(HexCoordinates, float)> { (coord, 1f) };
            queue.Add(coord);

            while (queue.Count > 0)
            {
                var current = queue[0];
                queue.RemoveAt(0);
                foreach (var direction in HexDirectionExtensions.Flat)
                {
                    var neighbor = (current.Neighbor(direction), 1f);
                    if (!Exists(neighbor.Item1) || visited.Contains(neighbor))
                    {
                        continue;
                    }

                    var ne = GetElevation(neighbor.Item1);
                    var nwe = GetWaterLevel(neighbor.Item1);
                    if (ne < elevation || nwe > ne)
                    {
                        visited.Add(neighbor);
                        queue.Add(neighbor.Item1);
                    }
                }
            }

            SetElevation(visited.ToList(), (short)elevation, water: true);
        }

        public void SmoothElevation(List<(HexCoordinates, float)> coordsList, float alpha = 1)
        {
            foreach (var (coords, weight) in coordsList)
            {
                float elevation = GetElevation(coords);
                var avg = elevation;
                foreach (var direction in HexDirectionExtensions.Flat)
                {
                    var neighbor = coords.Neighbor(direction);
                    avg += GetElevation(neighbor);
                }

                avg /= 7f;
                var newElevation = elevation + alpha * alpha * (avg - elevation);
                SetElevation(coords, weight, (short)newElevation, HeightMapData);
            }

            EditorWriteArrayToTexture(_heightMap, HeightMapData, EditorFullTextureR16);
        }

        private void SetElevation(HexCoordinates coords, float w, short newElevation, NativeArray<short> data)
        {
            var textureCoords = ToTextureCoords(coords);
            if (textureCoords.x >= _width | textureCoords.x < 0 | textureCoords.y >= _height | textureCoords.y < 0)
            {
                return;
            }

            var index = Mathf.Clamp((int)(textureCoords.y * _width + textureCoords.x), 0, data.Length - 1);
            var elevation = data[index];
            data[index] = (short)Mathf.Lerp(elevation, newElevation, w);
        }

        public void SetElevation(List<(HexCoordinates, float)> coordsList, short elevationDelta, bool water = false)
        {
            var data = water ? WaterHeightMapData : HeightMapData;
            foreach (var (coords, weight) in coordsList)
            {
                SetElevation(coords, weight, elevationDelta, data);
            }

            EditorWriteArrayToTexture(water ? _waterHeightMap : _heightMap, data, EditorFullTextureR16);
        }

        private void ChangeElevation(HexCoordinates coords, float w, short elevationDelta, NativeArray<short> data, int terraceHeight = 1, bool set = false)
        {
            var textureCoords = ToTextureCoords(coords);
            if (textureCoords.x >= _width | textureCoords.x < 0 | textureCoords.y >= _height | textureCoords.y < 0)
            {
                return;
            }

            var index = Mathf.Clamp((int)(textureCoords.y * _width + textureCoords.x), 0, data.Length - 1);
            var elevation = data[index];
            var newElevation = Mathf.Round((set ? elevationDelta : elevation + elevationDelta) / (float)terraceHeight) * terraceHeight;
            data[index] = (short)Mathf.Lerp(elevation, newElevation, w);
        }

        public void ChangeElevation(List<(HexCoordinates, float)> coordsList, int elevationDelta, int terraceHeight = 1, bool water = false, bool set = false)
        {
            var data = water ? WaterHeightMapData : HeightMapData;
            foreach (var (coords, weight) in coordsList)
            {
                ChangeElevation(coords, weight, (short)elevationDelta, data, terraceHeight, set);
            }

            EditorWriteArrayToTexture(water ? _waterHeightMap : _heightMap, data, EditorFullTextureR16);
        }

        public void FlattenElevation(HexCoordinates center, List<(HexCoordinates, float)> coordsList, bool water = false)
        {
            var textureCoords = ToTextureCoords(center);
            RenderTexture texRt;
            if (water)
            {
                texRt = WaterHeightMap;
            }
            else
            {
                texRt = HeightMap;
            }

            var tex = EditorReadRenderTexture(texRt);
            var data = tex.GetRawTextureData<short>();
            var index = Mathf.Clamp((int)(textureCoords.y * Width + textureCoords.x), 0, data.Length - 1);
            var centerElevation = data[index];
            foreach (var (coords, weight) in coordsList)
            {
                textureCoords = ToTextureCoords(coords);
                index = (int)(textureCoords.y * Width + textureCoords.x);
                data[index] = centerElevation;
            }

            tex.SetPixelData(WaterHeightMapData, 0);
            tex.Apply(false, false);
            EditorWriteToRenderTexture(texRt, tex);
        }

        public void SetLayerWeights(List<HexCoordinates> coordsList, int layerIndex)
        {
            var tex = EditorReadRenderTexture(LayersMap);
            var data = tex.GetRawTextureData<byte>();
            foreach (var coords in coordsList)
            {
                var textureCoords = ToTextureCoords(coords);
                if (textureCoords.x < 0 || textureCoords.x >= Width || textureCoords.y < 0 || textureCoords.y >= Height)
                {
                    continue;
                }

                var index = (int)(textureCoords.y * Width + textureCoords.x);
                data[index] = (byte)layerIndex;
            }

            tex.SetPixelData(WaterHeightMapData, 0);
            tex.Apply(false, false);
            EditorWriteToRenderTexture(LayersMap, tex);
        }

        private Texture2D EditorReadRenderTexture(RenderTexture rt)
        {
            var oldRt = RenderTexture.active;
            Texture2D tex = new Texture2D(rt.width, rt.height, rt.graphicsFormat, 0, TextureCreationFlags.DontInitializePixels | TextureCreationFlags.DontUploadUponCreate);
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); //WTF
            RenderTexture.active = oldRt;
            return tex;
        }

        private void EditorWriteToRenderTexture(RenderTexture rt, Texture2D tex)
        {
            WriteToRenderTexture(rt, tex, new Rect(0, 0, rt.width, rt.height));
        }

        private void EditorWriteArrayToTexture<T>(RenderTexture rt, NativeArray<T> data, Texture2D tex) where T : struct
        {
            if (tex == null)
            {
                tex = new Texture2D(rt.width, rt.height, rt.graphicsFormat, 0, TextureCreationFlags.DontInitializePixels | TextureCreationFlags.DontUploadUponCreate);
            }
            tex.SetPixelData(data, 0);
            tex.Apply(false, false);
            EditorWriteToRenderTexture(rt, tex);
        }
        #endregion



        public void SetChunkData(TerrainChunkState chunk)
        {
            _chunkQueue.Add(chunk);
            ScheduleChunkQueue();
        }

        private void ScheduleChunkQueue()
        {
            if (_chunkRoutine == null)
            {
                _chunkRoutineOwner = SharedGameObject.Instance;
                _chunkRoutine = _chunkRoutineOwner.StartCoroutine(ProcessChunkQueue());
            }
        }

        private bool ContainsChunk(ChunkCoordinates chunk)
        {
            int x = chunk.X * TerrainChunkState.Width - SubscribedTerrainOrigin.x;
            int z = chunk.Z * TerrainChunkState.Height - SubscribedTerrainOrigin.y;
            return (!UsesSubscribedTerrain || chunk.Dimension == _subscribedTerrainDimension) &&
                x >= 0 && z >= 0 && x + TerrainChunkState.Width <= Width && z + TerrainChunkState.Height <= Height;
        }

        private void ClearMaps()
        {
            for (int i = 0; i < HeightMapData.Length; i++)
            {
                HeightMapData[i] = 0;
                WaterHeightMapData[i] = 0;
                LayersMapData[i] = 0;
            }
            var oldRt = RenderTexture.active;
            try
            {
                RenderTexture.active = _heightMap;
                GL.Clear(false, true, Color.clear);
                RenderTexture.active = _waterHeightMap;
                GL.Clear(false, true, Color.clear);
                RenderTexture.active = _layersMap;
                GL.Clear(false, true, Color.clear);
            }
            finally { RenderTexture.active = oldRt; }
        }

        private IEnumerator ProcessChunkQueue()
        {
            yield return null; // Coalesce updates and wait for subscription application.
            if (!HeightMapData.IsCreated || SpacetimeService.conn == null)
            {
                // The terrain buffers were released or the connection torn down (logout/reconnect) while this
                // was scheduled; the next subscription rebuilds the maps from scratch.
                _chunkQueue.Clear();
                _chunkRoutine = null;
                yield break;
            }

            if (UsesSubscribedTerrain && SubscriptionQueries.IsWaitingOnSubscriptionUpdate)
            {
                // The completion event schedules the rebuild against the new subscription.
                _chunkQueue.Clear();
                _chunkRoutine = null;
                yield break;
            }

            if (UsesSubscribedTerrain && _refreshSubscribedTerrain)
            {
                var center = SubscriptionQueries.CurrentChunkCoords;
                SubscribedTerrainOrigin = new Vector2Int(
                    (center.X - SubscribedTerrainBufferSize / TerrainChunkState.Width / 2) * TerrainChunkState.Width,
                    (center.Z - SubscribedTerrainBufferSize / TerrainChunkState.Height / 2) * TerrainChunkState.Height);
                _subscribedTerrainDimension = center.Dimension;
                ClearMaps();
                _chunkQueue.Clear();
                // Read the current subscription, never retain chunks from a previous window.
                foreach (var chunk in SpacetimeService.conn.Db.TerrainChunkState.Iter())
                    _chunkQueue.Add(chunk);
                _refreshSubscribedTerrain = false;
            }

            var bigHeightMapData = HeightMapData;
            var bigWaterHeightMapData = WaterHeightMapData;
            var bigTextureMapData = LayersMapData;

            var heightMapData = ChunkHeightData;
            var waterHeightMapData = ChunkWaterData;
            var textureMapData = ChunkLayerData;

            void CommitChunkToTexture(ChunkCoordinates chunk)
            {
                ChunkTextureR16.SetPixelData(heightMapData, 0);
                ChunkTextureR16.Apply(false, false);
                WriteChunkToRenderTexture(_heightMap, ChunkTextureR16, chunk);

                ChunkTextureR16.SetPixelData(waterHeightMapData, 0);
                ChunkTextureR16.Apply(false, false);
                WriteChunkToRenderTexture(_waterHeightMap, ChunkTextureR16, chunk);

                ChunkTextureR8.SetPixelData(textureMapData, 0);
                ChunkTextureR8.Apply(false, false);
                WriteChunkToRenderTexture(_layersMap, ChunkTextureR8, chunk);
            }

            foreach (var chunk in _chunkQueue)
            {
                if (chunk == null || !ContainsChunk(chunk.Coordinates)) continue;
                var texChunkX = chunk.ChunkX * TerrainChunkState.Width - SubscribedTerrainOrigin.x;
                var texChunkZ = chunk.ChunkZ * TerrainChunkState.Height - SubscribedTerrainOrigin.y;
                for (var localX = 0; localX < TerrainChunkState.Width; localX++)
                {
                    for (var localZ = 0; localZ < TerrainChunkState.Height; localZ++)
                    {
                        int chunkIndex = chunk.GetIndex(localX, localZ);
                        int elevation = chunk.GetElevation(chunkIndex);
                        if (FloatingPlatforms.HasAny)
                        {
                            //Floating platforms raise the terrain to the water level on the server; draw the seabed (original elevation) under them
                            elevation = FloatingPlatforms.RenderElevation(
                                LargeHexTile.FromOffsetCoordinates(chunk.ChunkX * TerrainChunkState.Width + localX, chunk.ChunkZ * TerrainChunkState.Height + localZ, chunk.Dimension),
                                elevation,
                                chunk.GetOriginalElevation(chunkIndex));
                        }
                        var waterLevel = chunk.GetWaterLevelInt(chunkIndex);
                        var biome = chunk.GetBiome(chunkIndex);
                        var index = (TerrainChunkState.Height - localZ - 1) * TerrainChunkState.Width + localX; //We need to flip Z because Unity


                        // Set data
                        heightMapData[index] = (short)elevation;
                        waterHeightMapData[index] = (short)waterLevel;
                        textureMapData[index] = (byte)biome;

                        //Set data on big textures for raycasting
                        var texX = texChunkX + localX;
                        var texZ = texChunkZ + localZ;
                        var index2 = texZ * _width + texX;
                        bigHeightMapData[index2] = (short)elevation;
                        bigWaterHeightMapData[index2] = (short)waterLevel;
                        bigTextureMapData[index2] = (byte)biome;
                    }
                }

                CommitChunkToTexture(chunk.Coordinates);
            }

            // Off-region chunks should have their water set to the same height as the chunk we're in.
            var chunkRadius = SubscriptionQueries.TerrainChunkRadius;
            for (int chunkOffsetX = -chunkRadius; chunkOffsetX <= chunkRadius; chunkOffsetX++)
            {
                for (int chunkOffsetZ = -chunkRadius; chunkOffsetZ <= chunkRadius; chunkOffsetZ++)
                {
                    var region = WorldRegionState.Region;
                    if (region == null || SubscriptionQueries.CurrentChunkCoords.Dimension != Dimensions.OVERWORLD) continue;
                    var offset = new ChunkCoordinates((short)chunkOffsetX, (short)chunkOffsetZ, Dimensions.OVERWORLD);
                    var chunkCoord = SubscriptionQueries.CurrentChunkCoords + offset;
                    if (!ContainsChunk(chunkCoord)) continue;
                    if (chunkCoord.X >= region.RegionMinChunkX &&
                        chunkCoord.X <= region.RegionMaxChunkX &&
                        chunkCoord.Z >= region.RegionMinChunkZ &&
                        chunkCoord.Z <= region.RegionMaxChunkZ)
                    {
                        continue;
                    }

                    if (chunkCoord.X < 0 || chunkCoord.X >= region.WorldWidthChunks
                                         || chunkCoord.Z < 0 || chunkCoord.Z >= region.WorldHeightChunks)
                    {
                        continue;
                    }

                    var playerChunk = TerrainChunkState.Get(SubscriptionQueries.CurrentChunkCoords);
                    if (playerChunk == null) continue;
                    int playerChunkIndex = playerChunk.GetIndex(0, 0);
                    var elevation = playerChunk.GetElevation(playerChunkIndex);
                    var waterLevel = playerChunk.GetWaterLevelInt(playerChunkIndex);
                    var biome = playerChunk.GetBiome(playerChunkIndex);
                    var texChunkX = chunkCoord.X * TerrainChunkState.Width - SubscribedTerrainOrigin.x;
                    var texChunkZ = chunkCoord.Z * TerrainChunkState.Height - SubscribedTerrainOrigin.y;
                    for (var localX = 0; localX < TerrainChunkState.Width; localX++)
                    {
                        for (var localZ = 0; localZ < TerrainChunkState.Height; localZ++)
                        {
                            var index = (TerrainChunkState.Height - localZ - 1) * TerrainChunkState.Width + localX; //We need to flip Z because Unity

                            // Set data
                            heightMapData[index] = (short)elevation;
                            waterHeightMapData[index] = (short)waterLevel;
                            textureMapData[index] = (byte)biome;

                            //Set data on big textures for raycasting
                            var texX = texChunkX + localX;
                            var texZ = texChunkZ + localZ;
                            var index2 = texZ * _width + texX;
                            bigHeightMapData[index2] = (short)elevation;
                            bigWaterHeightMapData[index2] = (short)waterLevel;
                            bigTextureMapData[index2] = (byte)biome;
                        }
                    }

                    CommitChunkToTexture(chunkCoord);
                }
            }

            _chunkQueue.Clear();
            _chunkRoutine = null;
            if (UsesSubscribedTerrain)
                Shader.SetGlobalVector("_SubscribedTerrainOrigin", new Vector4(SubscribedTerrainOrigin.x, SubscribedTerrainOrigin.y, 1, 0));
        }

        private void WriteChunkToRenderTexture(RenderTexture writeTo, Texture2D writeWhat, ChunkCoordinates chunk)
        {
            var texChunkX = chunk.X * TerrainChunkState.Width - SubscribedTerrainOrigin.x;
            var texChunkZ = chunk.Z * TerrainChunkState.Height - SubscribedTerrainOrigin.y;
            var rect = new Rect(texChunkX, texChunkZ, TerrainChunkState.Width, TerrainChunkState.Height);
            WriteToRenderTexture(writeTo, writeWhat, rect);
        }

        private void WriteToRenderTexture(RenderTexture writeTo, Texture2D writeWhat, Rect writeToRect)
        {
            var oldRt = RenderTexture.active;
            var oldSrgb = GL.sRGBWrite;
            GL.sRGBWrite = false; //Use linear space
            RenderTexture.active = writeTo;

            GL.PushMatrix();
            GL.LoadPixelMatrix(0, writeTo.width, 0, writeTo.height);
            Graphics.DrawTexture(writeToRect, writeWhat);
            GL.PopMatrix();

            RenderTexture.active = oldRt;
            GL.sRGBWrite = oldSrgb;
        }
    }
}