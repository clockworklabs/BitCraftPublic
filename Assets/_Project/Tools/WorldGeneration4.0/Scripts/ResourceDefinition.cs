using System;
using BitCraft.Spacetime;
using BitCraft.WorldGeneration_4_0.Biomes;
using lisandroct.Core.Random;
using lisandroct.Core.Utils;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using BitCraft.WorldGeneration_4_0.Resources;
using System.Text;
using BitCraft.StaticData;
using Sirenix.OdinInspector;
using UnityEngine.Serialization;

namespace BitCraft.WorldGeneration_4_0.Resources
{
    [CreateAssetMenu(fileName = "NewEntity", menuName = "BitCraft/World Generation 4.0/New Entity")]
    public class ResourceDefinition : ScriptableObject
    {
        [SerializeField]
        private ResourceDetails _resourceDetails;

        public ResourceDetails ResourceDetails => _resourceDetails;

        [SerializeField]
        private ResourceBiome[] _biomes;

        public ResourceBiome[] Biomes => _biomes;

        public int Count => Biomes.Length;

        public ResourceBiome GetBiome(int index)
        {
            if (Biomes == null || Biomes.Length <= 0)
            {
                return null;
            }

            index = Mathf.Clamp(index, 0, Biomes.Length - 1);

            return Biomes[index];
        }

        public ResourceBiome GetBiome(BiomeDefinition biomeDefinition)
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
    }

    [Serializable]
    public class ResourceDetails
    {
        [SerializeField, Required]
        private ResourceClump clump;

        public int ClumpId => clump.id;

        [SerializeField]
        private bool _spawnsOnLand = true;

        public bool SpawnsOnLand => _spawnsOnLand;

        [SerializeField]
        [MinMax(0, 1000)]
        private Vector2 _landElevationRange = new Vector2(0, 1000);

        public Vector2 LandElevationRange => _landElevationRange;

        [SerializeField]
        private bool _spawnsInWater;

        public bool SpawnsInWater => _spawnsInWater;

        [SerializeField]
        [MinMax(0, 1000)]
        private Vector2 _waterDepthRange = new Vector2(0, 1000);

        public Vector2 WaterDepthRange => _waterDepthRange;

        [SerializeField, FormerlySerializedAs("_elevationMaxDelta")]
        private int _maxElevationDelta = 0;
        public int MaxElevationDelta => _maxElevationDelta;

        [SerializeField]
        private bool _clumpResourcesSpawnOnUnevenTerrain = false;
        public bool ClumpResourcesSpawnOnUnevenTerrain => _clumpResourcesSpawnOnUnevenTerrain;
    }

    [Serializable]
    public class ResourceBiome
    {
        [SerializeField]
        private BiomeDefinition _biome;

        public BiomeDefinition Biome => _biome;

        [SerializeField]
        [Range(0, 1)]
        private float _chance = 0.3f;

        public float Chance => _chance;

        [SerializeField]
        [MinMax(0, 1)]
        private Vector2 _noiseThreshold = new Vector2(0, 1);

        public Vector2 NoiseThreshold => _noiseThreshold;

        [SerializeField]
        private NoiseDetails _noise = NoiseDetails.Create();

        public NoiseDetails Noise => _noise;

        public float Get(Vector2 position) => NoiseHelper.Get(position, Noise.Scale, Noise.Octaves, Noise.Persistance, Noise.Lacunarity, Noise.GetOffset(100000f));

        public float Get(float x, float y) => Get(new Vector2(x, y));
    }
}