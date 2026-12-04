using System;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using BitCraft.WorldGeneration_4_0.Biomes;
using UnityEngine;

namespace BitCraft.WorldGeneration_4_0.Buildings
{
    [CreateAssetMenu(fileName = "NewBuilding", menuName = "BitCraft/World Generation 4.0/New Building")]
    public class BuildingDefinition : ScriptableObject
    {
        [SerializeField]
        private BuildingDetails _buildingDetails;
        public BuildingDetails BuildingDetails => _buildingDetails;

        [SerializeField]
        private BuildingBiome[] _biomes;

        public BuildingBiome[] Biomes => _biomes;

        public int BiomesCount => Biomes.Length;

        public BuildingBiome GetBiome(int index)
        {
            if (Biomes == null || Biomes.Length <= 0)
            {
                return null;
            }

            index = Mathf.Clamp(index, 0, Biomes.Length - 1);

            return Biomes[index];
        }

        public BuildingBiome GetBiome(BiomeDefinition biomeDefinition)
        {
            if (Biomes == null || Biomes.Length <= 0)
            {
                return null;
            }

            for (int i = 0, n = Biomes.Length; i < n; i++)
            {
                var biome = Biomes[i];
                if (biome.Biome == biomeDefinition)
                {
                    return biome;
                }
            }

            return null;
        }

        public int GetBiomeIndex(BiomeDefinition biomeDefinition)
        {
            if (Biomes == null || Biomes.Length <= 0)
            {
                return -1;
            }

            for (int i = 0, n = Biomes.Length; i < n; i++)
            {
                var biome = Biomes[i];
                if (biome.Biome == biomeDefinition)
                {
                    return i;
                }
            }

            return -1;
        }
    }

    [Serializable]
    public class BuildingDetails
    {
        [SerializeField]
        private Building _buildingDesc;
        public int Id => _buildingDesc.id;
        public HexCoordinates[] Footprint => _buildingDesc.footprint.tiles.Select(tile => new HexCoordinates(tile.x, tile.z, Dimensions.OVERWORLD)).ToArray();

        public int Health => _buildingDesc.maxHealth;

        [SerializeField]
        private GameObject _prefab;
        public GameObject Prefab => _prefab;
    }

    [Serializable]
    public class BuildingBiome : ISerializationCallbackReceiver
    {
        [SerializeField]
        private BiomeDefinition _biome;
        public BiomeDefinition Biome => _biome;

        [SerializeField]
        private int _max;
        public int Max => _max;

        [SerializeField]
        private PoissonDiscSamplingDetails _poissonDiscSampling;
        public PoissonDiscSamplingDetails PoissonDiscSampling => _poissonDiscSampling;

        private bool Dirty { get; set; } = true;
        private Vector2Int Size { get; set; }

        void ISerializationCallbackReceiver.OnBeforeSerialize() { }

        void ISerializationCallbackReceiver.OnAfterDeserialize()
        {
            Dirty = true;
        }

        // private void Compute(HexGraph graph)
        // {
        //     // if (!Dirty && Size == size)
        //     // {
        //     //     return;
        //     // }
        //     //
        //     // Dirty = false;
        //     //
        //     // Size = size;
        //
        //     var width = Size.x;
        //     var depth = Size.y;
        //
        //     var random = new PRNG(PoissonDiscSampling.Seed);
        //
        //     // NoiseMap = lisandroct.Core.Random.Noise.GetMap(width, depth, PoissonDiscSampling.Seed, PoissonDiscSampling.Scale * step, PoissonDiscSampling.Octaves, PoissonDiscSampling.Persistance, PoissonDiscSampling.Lacunarity, offset);
        //     
        //     List<OffsetCoordinates> GetValidIndices(HexGraph graph)
        //     {
        //         return null;
        //         // for (int i = 0, n = graph.Count; i < n; i++)
        //         // {
        //         //     var node = graph.Get(i);
        //         // }
        //         // for (int i = 0, n = availableIndices.Length; i < n; i++)
        //         // {
        //         //     int coordinateIndex = availableIndices[i];
        //         //     OffsetCoordinates offset = coordinates[coordinateIndex];
        //         //     HexCoordinates hex = HexCoordinates.FromOffsetCoordinates(offset.X, offset.Z);
        //         //     if (!hex.IsCenter())
        //         //     {
        //         //         continue;
        //         //     }
        //         //
        //         //     HexCoordinates terrainHex = hex.TerrainCoordinates().Item1;
        //         //     OffsetCoordinates terrainOffset = terrainHex.ToOffsetCoordinates();
        //         //     TerrainCellState cell = graph.Get(terrainOffset);
        //         //     if (cell.ZoningType != ZoningTypes.PlayerStartCell)
        //         //     {
        //         //         continue;
        //         //     }
        //         //
        //         //     bool flat = CheckNeighbors(terrainOffset, FlatAreaRadius, graph, c => c.Elevation == cell.Elevation);
        //         //     if (!flat)
        //         //     {
        //         //         continue;
        //         //     }
        //         //
        //         //     validIndices.AddIndex(i, hex);
        //         // }
        //         //
        //         // Debug.Log("Valid indices: " + validIndices.Count);
        //         //
        //         // return validIndices;
        //     }
        // }
        //
        // public float Get(HexGraph graph, float x, float y)
        // {
        //     Compute(graph);
        //
        //     var i = Mathf.RoundToInt(x);
        //     var j = Mathf.RoundToInt(y);
        //
        //     return 0f;
        //
        //     // if (i < 0 || i >= NoiseMap.GetLength(0) || j < 0 || j >= NoiseMap.GetLength(1))
        //     // {
        //     //     return 0;
        //     // }
        //     //
        //     // return NoiseMap[i, j];
        // }
        //
        // public float Get(HexGraph graph, Vector2 position) => Get(graph, position.x, position.y);
    }
}