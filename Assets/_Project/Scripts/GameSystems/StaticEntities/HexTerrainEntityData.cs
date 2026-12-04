using System.Collections.Generic;
using System.Linq;
using lisandroct.Core.Utils;
using UnityEngine;
using BitCraft.Spacetime;

namespace BitCraft
{
    [System.Serializable]
    public struct HexTerrainEntityInstance
    {
        public float heightScale;
        public float widthScale;
        public float rotation;
        public HexCoordinates location;
        public int entityIndex;
    }

    [System.Serializable]
    public struct HexTerrainEntity
    {
        public GameObject prefab;
        [Range(1, 64)]
        public int brushSize;
        [Range(0, 1)]
        public float brushSmoothness;
        [Range(0, 1)]
        public float brushDensity;
        public bool centerOnly;
        public bool randomRotation;
        public bool randomScale;
        [MinMax(0, 10)]
        public Vector2 randomXZScale;
        [MinMax(0, 10)]
        public Vector2 randomYScale;
    }

    public class HexTerrainEntityData : ScriptableObject
    {
        [SerializeField]
        private List<HexTerrainEntityInstance> _entityInstances = new List<HexTerrainEntityInstance>();
        public List<HexTerrainEntityInstance> EntityInstances => _entityInstances;

        [SerializeField]
        private List<HexTerrainEntity> _entities = new List<HexTerrainEntity>();
        public List<HexTerrainEntity> Entities => _entities;

        private Dictionary<HexCoordinates, HexTerrainEntityInstance> _entitiesByCoords;

        public void AddEntity(GameObject prefab)
        {
            if (prefab == null)
            {
                return;
            }

            var prev = Entities.Count > 0 ? Entities.Last() : new HexTerrainEntity
            {
                brushSize = 40,
                brushSmoothness = 0.4f,
                brushDensity = 0.6f
            };

            Entities.Add(new HexTerrainEntity
            {
                prefab = prefab,
                brushSize = prev.brushSize,
                brushSmoothness = prev.brushSmoothness,
                brushDensity = prev.brushDensity,
                centerOnly = prev.centerOnly,
                randomRotation = prev.randomRotation,
                randomScale = prev.randomScale,
                randomXZScale = prev.randomXZScale,
                randomYScale = prev.randomYScale
            });
        }

        public void RemoveEntity(int index)
        {
            Entities.RemoveAt(index);
            for (var i = EntityInstances.Count - 1; i >= 0; i--)
            {
                var instance = EntityInstances[i];
                if (instance.entityIndex == index)
                {
                    RemoveInstance(i);
                }
                else if (instance.entityIndex > index)
                {
                    instance.entityIndex--;
                    EntityInstances[i] = instance;
                }
            }
        }

        public void UpdateEntityPrefab(int index, GameObject prefab)
        {
            if (prefab == null || index < 0 || index >= Entities.Count)
            {
                return;
            }

            var entity = Entities[index];
            entity.prefab = prefab;
            Entities[index] = entity;

            AddEntity(prefab);
            RemoveEntity(Entities.Count - 1);
        }

        public void AddInstance(HexTerrainEntityInstance instance)
        {
            if (instance.entityIndex < 0)
            {
                return;
            }
            EntityInstances.Add(instance);
        }

        public void RemoveInstance(int index)
        {
            if (index < 0 || index >= EntityInstances.Count)
            {
                return;
            }

            EntityInstances.RemoveAt(index);
        }

        public bool EntityExists(HexCoordinates coordinates)
        {
            for (int i = 0, n = EntityInstances.Count; i < n; i++)
            {
                if (_entityInstances[i].location.Equals(coordinates))
                {
                    return true;
                }
            }
            return false;
        }

        // public void SpawnResource(ResourceDeposit state)
        // {
        //     var models = GameResourceAssetManager.GetModels(state.ResourceId);
        //     if (models == null)
        //     {
        //         return;
        //     }
        //     var chosenModel = state.Quantity > 0 ? models.available : models.depleted;
        //     var chosenKey = GameResourceAssetManager.GetModelId(state.ResourceId, state.Quantity);
        //     var feature = Feature.Get(chosenKey, chosenModel, _featurePrefab);

        //     // Clear out canvas
        //     feature.canvas.worldCamera = _mainCamera;
        //     feature.canvas.gameObject.SetActive(false);
        //     foreach (Transform child in feature.canvas.transform)
        //     {
        //         Destroy(child.gameObject);
        //     }

        //     if (feature.label.gameObject.activeSelf)
        //     {
        //         feature.label.gameObject.SetActive(false);
        //     }

        //     feature.transform.SetParent(transform);
        //     var terrainCell = new TerrainCellState();
        //     TerrainChunk.GetTerrainCellState(state.Coordinates.Scale(1 / 3f), terrainCell);
        //     var newPosition = state.Coordinates.ToCenterPosition();
        //     var hash = HexMetrics.SampleHashGrid(newPosition);
        //     newPosition.y = terrainCell.Position.y;
        //     feature.transform.position = newPosition;
        //     feature.transform.localRotation = Quaternion.Euler(0f, 360f * hash, 0f);
        //     Resources[state.Coordinates.GetHashCode()] = (feature, state.Quantity);
        // }

        // public void SetChunkData(TerrainChunk chunk)
        // {
        //     // TODO: Note that this doesn't use ToTextureCoords. I predict this may eventually cause problems
        //     var heightMapData = heightMap.GetRawTextureData<short>();
        //     var waterHeightMapData = waterHeightMap.GetRawTextureData<short>();
        //     var wetnessMapData = wetnessMap.GetRawTextureData<byte>();
        //     var tempMapData = tempMap.GetRawTextureData<byte>();
        //     var textureMapData = textureMap.GetRawTextureData<byte>();

        //     var terrainCell = new TerrainCellState();
        //     var texChunkX = chunk.ChunkX;
        //     var texChunkZ = chunk.ChunkZ;
        //     for (var localX = 0; localX < TerrainChunk.Width; localX++)
        //     {
        //         for (var localZ = 0; localZ < TerrainChunk.Height; localZ++)
        //         {
        //             var texX = texChunkX * TerrainChunk.Width + localX;
        //             var texZ = texChunkZ * TerrainChunk.Height + localZ;
        //             var i = localZ * TerrainChunk.Width + localX;
        //             chunk.Get(new OffsetCoordinates((short)localX, (short)localZ), terrainCell);
        //             var elevation = terrainCell.Elevation;
        //             var avgAnnualPrecip = terrainCell.AvgAnnualPrecipitation;
        //             var waterLevel = terrainCell.WaterLevel;
        //             var avgAnnualTemp = terrainCell.AvgAnnualTemperature;
        //             var index = (int)(texZ * textureWidth + texX);

        //             // Set data
        //             heightMapData[index] = (short)elevation;
        //             waterHeightMapData[index] = (short)waterLevel;
        //             wetnessMapData[index] = (byte)avgAnnualPrecip;
        //             tempMapData[index] = (byte)avgAnnualTemp;
        //             textureMapData[index] = (byte)(avgAnnualPrecip < 40 ? 1 : avgAnnualPrecip < 60 ? 2 : 3);
        //         }
        //     }
        //     heightMap.Apply(false, false);
        //     waterHeightMap.Apply(false, false);
        //     wetnessMap.Apply(false, false);
        //     tempMap.Apply(false, false);
        //     textureMap.Apply(false, false);
        // }
    }

}