using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Managed;
using BitCraft._Project.Tools.WorldGenDOTS.Enumerations;
using BitCraft._Project.Tools.WorldGenDOTS.Jobs;
using BitCraft._Project.Tools.WorldGenDOTS.System;
using BitCraft._Project.Tools.WorldGenDOTS.Utilities;
using BitCraft.Tools;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using BitCraft.Spacetime;
using lisandroct.Core.Utils;
using Unity.Burst;
using Unity.Jobs;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace BitCraft.WorldGeneration_4_0
{
    public class WorldDebugMesh
    {
        private static readonly int WorldSpaceSamplingProperty = Shader.PropertyToID("_WorldSpaceSampling");
        private static readonly int SamplingOffsetProperty = Shader.PropertyToID("_SamplingOffset");
        private static readonly int HexHeightMapProperty = Shader.PropertyToID("_HexHeightMap");
        private static readonly int HexTerrainHeightMapProperty = Shader.PropertyToID("_HexTerrainHeightMap");
        private static readonly int TextureMapProperty = Shader.PropertyToID("_TextureMap");

        private static readonly int TexturesProperty = Shader.PropertyToID("_Textures");
        private static readonly int NormalsMapProperty = Shader.PropertyToID("_NormalMaps");
        private static readonly int Textures2Property = Shader.PropertyToID("_Textures2");
        private static readonly int NormalMaps2Property = Shader.PropertyToID("_NormalMaps2");
        private static readonly int TextureParametersProperty = Shader.PropertyToID("_TextureParameters");

        private static readonly int GlobalHexTerrainTextureMapProperty = Shader.PropertyToID("_HexTerrainTextureMap");
        private static readonly int GlobalHexTerrainSamplingOffsetProperty = Shader.PropertyToID("_HexTerrainSamplingOffset");
        private static readonly int GlobalHexTerrainTexturesProperty = Shader.PropertyToID("_HexTerrainTextures");
        private static readonly int GlobalHexTerrainTextures2Property = Shader.PropertyToID("_HexTerrainTextures2");
        private static readonly int GlobalHexTerrainTextureParametersProperty = Shader.PropertyToID("_HexTerrainTextureParameters");

        private GameObject GameObject { get; }
        private MeshRenderer TerrainMeshRenderer { get; }
        private MeshFilter TerrainMeshFilter { get; }
        private MeshFilter WaterMeshFilter { get; }
        private Transform TerrainTransform => TerrainMeshFilter.transform;
        private Transform WaterTransform => WaterMeshFilter.transform;
        private GameObject FootprintRoot { get; set; }

        private HexTerrainMeshBuilder TerrainMeshBuilder { get; }
        private HexTerrainMeshBuilder WaterMeshBuilder { get; }

        private Material TerrainMaterial { get; }
        private Material WaterMaterial { get; }

        private Texture2D TerrainHeightMap { get; }
        private Texture2D TerrainTextureMap { get; }
        private Texture2D WaterHeightMap { get; }

        private Texture2DArray DiffuseTextureArray0 { get; set; }
        private Texture2DArray DiffuseTextureArray1 { get; set; }
        private Texture2DArray NormalTextureArray0 { get; set; }
        private Texture2DArray NormalTextureArray1 { get; set; }
        private Texture2D TextureParameters { get; set; }

        private bool _showEntities;
        private GameObject _footprintPreview;

        private Vector3 _position;
        public Vector3 Position
        {
            get => _position;
            set
            {
                _position = value;

                if (GameObject != null)
                {
                    var position = HexCoordinates.FromPosition(value, 0, true).ToCenterPosition(true);
                    var oldPosition = TerrainTransform.position;
                    if (!Mathf.Approximately(position.x, oldPosition.x) ||
                        !Mathf.Approximately(position.y, oldPosition.y) ||
                        !Mathf.Approximately(position.z, oldPosition.z))
                    {
                        TerrainTransform.position = position;
                        WaterTransform.position = position;
                        _dirtyEntities = true;
                    }
                }
            }
        }

        private static int? _radius;
        public static int Radius
        {
            get
            {
                if (!_radius.HasValue)
                {
                    _radius = EditorPrefs.GetInt("WorldDefinitionDebugMeshRadius", 64);
                }

                return _radius.Value;
            }
            set
            {
                value = Mathf.Clamp(value, 32, 128);
                _radius = value;
                EditorPrefs.SetInt("WorldDefinitionDebugMeshRadius", value);
            }
        }

        private static int? _resourcesPoolsSize;
        public static int PoolsSize
        {
            get
            {
                if (!_resourcesPoolsSize.HasValue)
                {
                    _resourcesPoolsSize = EditorPrefs.GetInt("WorldDefinitionDebugMeshPoolsSize", 1024);
                }

                return _resourcesPoolsSize.Value;
            }
            set
            {
                value = Mathf.Clamp(value, 0, 2048);
                _resourcesPoolsSize = value;
                EditorPrefs.SetInt("WorldDefinitionDebugMeshPoolsSize", value);
            }
        }

        private int MeshRadius { get; set; }

        public Bounds Bounds => TerrainMeshRenderer.bounds;

        private List<GameObject> Entities { get; } = new List<GameObject>();
        private Dictionary<int, List<GameObject>> ResourcesPools { get; } = new Dictionary<int, List<GameObject>>();
        private Dictionary<int, int> PrefabIdByResourceId { get; } = new Dictionary<int, int>();
        private HashSet<int> PrevEntitiesCoordinates { get; set; } = new HashSet<int>();
        private HashSet<int> EntitiesCoordinates { get; set; } = new HashSet<int>();

        private X_WorldGenInfo _worldGenInfo => X_WorldGeneration.SharedWorld;
        private bool _dirtyEntities;

        public WorldDebugMesh(Vector2Int size)
        {
            var textureSize = new Vector2Int(WorldDefinition.TerrainChunkWidth * size.x, WorldDefinition.TerrainChunkHeight * size.y);
            TerrainHeightMap = new Texture2D(textureSize.x, textureSize.y, TextureFormat.R16, false, true);
            TerrainTextureMap = new Texture2D(textureSize.x, textureSize.y, TextureFormat.R8, false, true);
            WaterHeightMap = new Texture2D(textureSize.x, textureSize.y, TextureFormat.R16, false, true);

            var defaultTerrainMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/StaticAssets/Materials/Terrain/Editor/DefaultTexturedTerrain.mat");
            TerrainMaterial = new Material(defaultTerrainMaterial);
            TerrainMaterial.SetInt(WorldSpaceSamplingProperty, 1);
            TerrainMaterial.SetVector(SamplingOffsetProperty, Vector3.zero);
            TerrainMaterial.SetTexture(HexHeightMapProperty, TerrainHeightMap);
            TerrainMaterial.SetTexture(TextureMapProperty, TerrainTextureMap);

            Shader.SetGlobalVector("_SubscribedTerrainOrigin", Vector4.zero);
            Shader.SetGlobalTexture(GlobalHexTerrainTextureMapProperty, TerrainTextureMap);

            var defaultWaterMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/StaticAssets/Materials/Terrain/Editor/DefaultWater.mat");
            WaterMaterial = new Material(defaultWaterMaterial);
            WaterMaterial.SetInt(WorldSpaceSamplingProperty, 1);
            WaterMaterial.SetVector(SamplingOffsetProperty, Vector3.zero);
            WaterMaterial.SetTexture(HexHeightMapProperty, WaterHeightMap);
            WaterMaterial.SetTexture(HexTerrainHeightMapProperty, TerrainHeightMap);

            GameObject = new GameObject("Mesh") { hideFlags = HideFlags.DontSave };

            var terrainGO = new GameObject("Terrain", typeof(MeshFilter), typeof(MeshRenderer));
            terrainGO.transform.SetParent(GameObject.transform);
            TerrainMeshRenderer = terrainGO.GetComponent<MeshRenderer>();
            TerrainMeshFilter = terrainGO.GetComponent<MeshFilter>();
            TerrainMeshRenderer.sharedMaterial = TerrainMaterial;

            var waterGO = new GameObject("Water", typeof(MeshFilter), typeof(MeshRenderer));
            waterGO.transform.SetParent(GameObject.transform);
            WaterMeshFilter = waterGO.GetComponent<MeshFilter>();
            waterGO.GetComponent<MeshRenderer>().sharedMaterial = WaterMaterial;

            TerrainMeshBuilder = new HexTerrainMeshBuilder();
            WaterMeshBuilder = new HexTerrainMeshBuilder();
        }

        public void Destroy()
        {
            X_WorldGeneration.Instance.Halt();
            _worldGenInfo?.Dispose();

            Object.DestroyImmediate(TerrainHeightMap);
            Object.DestroyImmediate(WaterHeightMap);
            Object.DestroyImmediate(TerrainTextureMap);

            Object.DestroyImmediate(DiffuseTextureArray0);
            Object.DestroyImmediate(DiffuseTextureArray1);
            Object.DestroyImmediate(NormalTextureArray0);
            Object.DestroyImmediate(NormalTextureArray1);
            Object.DestroyImmediate(TextureParameters);

            if (TerrainMeshFilter != null)
            {
                Object.DestroyImmediate(TerrainMeshFilter.sharedMesh);
            }
            if (TerrainMeshFilter != null)
            {
                Object.DestroyImmediate(WaterMeshFilter.sharedMesh);
            }

            Object.DestroyImmediate(TerrainMaterial);
            Object.DestroyImmediate(WaterMaterial);

            Object.DestroyImmediate(GameObject);
            if (FootprintRoot != null)
            {
                Object.DestroyImmediate(FootprintRoot);
            }
        }

        private void DestroyMeshes()
        {
            if (TerrainMeshFilter != null)
            {
                Object.DestroyImmediate(TerrainMeshFilter.sharedMesh);
            }

            if (TerrainMeshFilter != null)
            {
                Object.DestroyImmediate(WaterMeshFilter.sharedMesh);
            }
        }

        private void CreateMeshes()
        {
            TerrainMeshBuilder.CreateMesh(mesh =>
            {
                if (TerrainMeshFilter == null)
                {
                    return;
                }

                mesh.indexFormat = Radius <= 16 ? IndexFormat.UInt16 : IndexFormat.UInt32;

                TerrainMeshFilter.mesh = mesh;
            }, Radius);

            WaterMeshBuilder.CreateMesh(mesh =>
            {
                if (WaterMeshFilter == null)
                {
                    return;
                }

                mesh.indexFormat = Radius <= 16 ? IndexFormat.UInt16 : IndexFormat.UInt32;

                WaterMeshFilter.mesh = mesh;
            }, Radius);
        }

        public void UpdateMesh()
        {
            if (MeshRadius == Radius)
            {
                return;
            }

            DestroyMeshes();
            CreateMeshes();
        }

        public void Update(WorldDefinition worldDefinition, GameObject footprintPreview, bool showEntities)
        {
            X_WorldGeneration.UpdateSharedWorld(worldDefinition);
            _footprintPreview = footprintPreview;
            _showEntities = showEntities;

            ClearResources();

            if (MeshRadius != Radius)
            {
                DestroyMeshes();
            }

            X_WorldGeneration.Instance.GenerateWorld(_worldGenInfo, X_WorldGenerator.DefaultWorldGenParameters,
                UpdateCallback);
        }

        /// <summary>
        /// 
        /// </summary>
        private void UpdateCallback()
        {
            if (MeshRadius != Radius)
            {
                CreateMeshes();
            }

            UpdateTextures();
            UpdateLayers(_worldGenInfo.WorldDefinition);

            if (_showEntities)
            {
                UpdateEntities();
            }
        }

        public void UpdateEntitiesOnly(WorldDefinition worldDefinition, GameObject footprintPreview)
        {
            if (_worldGenInfo == null)
            {
                Update(worldDefinition, footprintPreview, true);
            }
            else
            {
                ClearResources();

                var genParams = X_WorldGenerator.DefaultWorldGenParameters;
                genParams.SetFilterCode(X_WorldGenFilterCode.EntitiesOnly);
                X_WorldGeneration.Instance.GenerateWorld(_worldGenInfo, genParams, UpdateEntities);
            }
        }

        private void ClearResources()
        {
            for (int i = 0, n = Entities.Count; i < n; i++)
            {
                Object.DestroyImmediate(Entities[i]);
            }
            foreach (var list in ResourcesPools.Select(pair => pair.Value))
            {
                for (int i = 0, n = list.Count; i < n; i++)
                {
                    Object.DestroyImmediate(list[i]);
                }
            }

            if (FootprintRoot != null)
            {
                GameObject.DestroyImmediate(FootprintRoot);
            }

            Entities.Clear();
            ResourcesPools.Clear();
            PrefabIdByResourceId.Clear();
            PrevEntitiesCoordinates.Clear();
            EntitiesCoordinates.Clear();
        }

        private void UpdateTextures()
        {
            var terrainData = TerrainHeightMap.GetRawTextureData<short>();
            var biomesData = TerrainTextureMap.GetRawTextureData<byte>();
            var waterData = WaterHeightMap.GetRawTextureData<short>();

            new X_EditorToolJobs.SetMeshTerrainTextureJob()
            {
                TerrainNodes = _worldGenInfo.TerrainNodes,
                TerrainData = terrainData,
                BiomesData = biomesData,
                WaterData = waterData,
                TerrainHeightMapWidth = TerrainHeightMap.width,
            }.Schedule(_worldGenInfo.TerrainNodesLength, 1).Complete();

            //apply the textures
            TerrainHeightMap.Apply();
            TerrainTextureMap.Apply();
            WaterHeightMap.Apply();
        }

        private void UpdateLayers(WorldDefinition worldDefinition)
        {
            Object.DestroyImmediate(DiffuseTextureArray0);
            Object.DestroyImmediate(DiffuseTextureArray1);
            Object.DestroyImmediate(NormalTextureArray0);
            Object.DestroyImmediate(NormalTextureArray1);
            Object.DestroyImmediate(TextureParameters);

            var layers = new HexTerrainLayer[worldDefinition.BiomesMap.Count];
            for (int i = 0, n = layers.Length; i < n; i++)
            {
                layers[i] = worldDefinition.BiomesMap.GetBiome(i).Layer;
            }
            DiffuseTextureArray0 = HexTerrainLayer.DiffuseTextureArray(layers);
            DiffuseTextureArray1 = HexTerrainLayer.DiffuseTextureArray(layers, true);
            NormalTextureArray0 = HexTerrainLayer.NormalMapArray(layers);
            NormalTextureArray1 = HexTerrainLayer.NormalMapArray(layers, true);
            TextureParameters = HexTerrainLayer.TextureParameters(layers);

            TerrainMaterial.SetTexture(TexturesProperty, DiffuseTextureArray0);
            TerrainMaterial.SetTexture(Textures2Property, DiffuseTextureArray1);
            TerrainMaterial.SetTexture(NormalsMapProperty, NormalTextureArray0);
            TerrainMaterial.SetTexture(NormalMaps2Property, NormalTextureArray1);
            TerrainMaterial.SetTexture(TextureParametersProperty, TextureParameters);

            WaterMaterial.SetTexture(TexturesProperty, DiffuseTextureArray0);
            WaterMaterial.SetTexture(Textures2Property, DiffuseTextureArray1);
            WaterMaterial.SetTexture(NormalsMapProperty, NormalTextureArray0);
            WaterMaterial.SetTexture(NormalMaps2Property, NormalTextureArray1);
            WaterMaterial.SetTexture(TextureParametersProperty, TextureParameters);

            Shader.SetGlobalTexture(GlobalHexTerrainTexturesProperty, DiffuseTextureArray0);
            Shader.SetGlobalTexture(GlobalHexTerrainTextures2Property, DiffuseTextureArray1);
            Shader.SetGlobalTexture(GlobalHexTerrainTextureParametersProperty, TextureParameters);
        }

        private void UpdateEntities()
        {
            WorldGenStaticDataCache.GenerateCache();
            WorldGenStaticDataCache.GeneratePrefabCache();

            (PrevEntitiesCoordinates, EntitiesCoordinates) = (EntitiesCoordinates, PrevEntitiesCoordinates);

            if (FootprintRoot != null)
            {
                GameObject.DestroyImmediate(FootprintRoot);
            }
            FootprintRoot = new GameObject("Footprints") { hideFlags = HideFlags.DontSave };

            EntitiesCoordinates.Clear();
            var center = HexCoordinates.FromPosition(Position, 0, false);
            const HexDirection outDirection = HexDirection.Ne; // direction to move out for every ring
            var coordinates = center;
            AddEntity(coordinates);
            for (int i = 1, n = Radius * 3; i <= n; i++)
            {
                coordinates = coordinates.Neighbor(outDirection);
                var direction = outDirection.NextFlat().NextFlat();
                for (var j = 0; j != 6; ++j)
                {
                    for (var k = 0; k != i; ++k)
                    {
                        coordinates = coordinates.Neighbor(direction);
                        AddEntity(coordinates);
                    }
                    direction = direction.NextFlat();
                }
            }

            for (var i = Entities.Count - 1; i >= 0; i--)
            {
                var entity = Entities[i];
                var entityCoordinates = HexCoordinates.FromPosition(entity.transform.position, 0, false);
                var entityIndex = X_HexCoordinates.GetIndex(entityCoordinates, _worldGenInfo.EntityWidth,
                    _worldGenInfo.EntityDepth);
                if (EntitiesCoordinates.Contains(entityIndex))
                {
                    continue;
                }
                var prefabId = PrefabIdByResourceId[entity.GetInstanceID()];
                ResourcesPools.TryGetValue(prefabId, out var pool);
                if (pool == null || pool.Count >= PoolsSize)
                {
                    Object.DestroyImmediate(entity);
                }
                else
                {
                    entity.SetActive(false);
                    pool.Add(entity);
                }
                Entities.RemoveAtSwapBack(i);
            }

            void AddEntity(HexCoordinates coords)
            {
                var index = X_HexCoordinates.GetIndex(coords, _worldGenInfo.EntityWidth, _worldGenInfo.EntityDepth);
                if (index < 0)
                {
                    return;
                }

                EntitiesCoordinates.Add(index);
                if (PrevEntitiesCoordinates.Contains(index))
                {
                    return;
                }

                var node = _worldGenInfo.EntityNodes[index];
                GameObject prefab;
                Quaternion rotation;
                if (node.HasBuilding &&
                    _worldGenInfo.BuildingDatas.TryGetValue(node.BuildingDataId, out var buildingData) &&
                    buildingData.BuildingDefId >= 0)
                {
                    var building = _worldGenInfo.WorldDefinition.BuildingsMap.GetBuilding(buildingData.BuildingDefId);
                    prefab = building.BuildingDetails.Prefab;
                    rotation = Quaternion.LookRotation(buildingData.Direction.Forward(), Vector3.up);

                    if (_footprintPreview != null &&
                        building.BuildingDetails.Footprint != null &&
                        building.BuildingDetails.Footprint.Length > 0)
                    {
                        SmallHexTile center = new SmallHexTile(node.Coordinates);
                        foreach (var footprint in building.BuildingDetails.Footprint)
                        {
                            SmallHexTile footprintTile = new SmallHexTile(center.Coordinates.X + footprint.X, center.Coordinates.Z + footprint.Z, 0).RotateAround(
                        center, (int)buildingData.Direction / 2);
                            Vector3 footprintPosition = footprintTile.ToCenterPosition(node.GetElevation(_worldGenInfo.TerrainNodes));
                            GameObject footprintObj = Object.Instantiate(_footprintPreview, Vector3.zero, Quaternion.identity, FootprintRoot.transform) as GameObject;
                            footprintObj.transform.position = footprintPosition;
                        }
                    }
                }
                else if (node.HasResource && node.IsResourceCenter &&
                        _worldGenInfo.ResourceDatas.TryGetValue(node.ResourceDataId, out var resourceData) &&
                        resourceData.ResourceId >= 0)
                {
                    prefab = WorldGenStaticDataCache.ResourcePrefabs[resourceData.ResourceId];
                    if (resourceData.HasDirection)
                    {
                        rotation = Quaternion.LookRotation(resourceData.Direction.Forward(), Vector3.up);
                    }
                    else
                    {
                        rotation = Quaternion.LookRotation(Random.insideUnitCircle.sX0Y(), Vector3.up);
                    }

                    var footprints = WorldGenStaticDataCache.ResourceFootprints[resourceData.ResourceId];
                    if (_footprintPreview != null && footprints != null && footprints.Length > 0)
                    {
                        SmallHexTile center = new SmallHexTile(node.Coordinates);
                        foreach (var footprint in footprints)
                        {
                            SmallHexTile footprintTile = new SmallHexTile(node.Coordinates.X + footprint.X, node.Coordinates.Z + footprint.Z, 0).RotateAround(
                        center, (int)resourceData.Direction / 2);
                            Vector3 footprintPosition = footprintTile.ToCenterPosition(node.GetElevation(_worldGenInfo.TerrainNodes));
                            GameObject footprintObj = Object.Instantiate(_footprintPreview, Vector3.zero, rotation, FootprintRoot.transform) as GameObject;
                            footprintObj.transform.position = footprintPosition;
                        }
                    }
                }
                else
                {
                    return;
                }

                if (prefab == null)
                {
                    Debug.LogError(
                        $"No prefab for resource id {(_worldGenInfo.ResourceDatas.TryGetValue(node.ResourceDataId, out var resourceDataPrefab) ? resourceDataPrefab.ResourceId : -1)}");
                    return;
                }

                var prefabId = prefab.GetInstanceID();
                ResourcesPools.TryGetValue(prefabId, out var pool);
                if (pool == null)
                {
                    pool = new List<GameObject>();
                    ResourcesPools[prefabId] = pool;
                }

                var position = node.GetWorldPosition(_worldGenInfo.TerrainNodes);
                GameObject resource;
                if (pool.Count <= 0)
                {
                    resource = Object.Instantiate(prefab, position, rotation, GameObject.transform);
                    PrefabIdByResourceId[resource.GetInstanceID()] = prefabId;
                }
                else
                {
                    var lastIndex = pool.Count - 1;
                    resource = pool[lastIndex];
                    pool.RemoveAt(lastIndex);

                    resource.SetActive(true);
                    resource.transform.position = position;
                    resource.transform.rotation = rotation;
                }

                Entities.Add(resource);
            }
        }

        /// <summary>
        /// 
        /// </summary>
        public void CheckDirtyEntities()
        {
            if (!_dirtyEntities) return;

            if (_worldGenInfo == null || _worldGenInfo.Locked) return;

            _footprintPreview = null;
            if (_showEntities)
            { UpdateEntities(); }

            _dirtyEntities = false;
        }
    }
}