using BitCraft._Project.Tools.WorldGenDOTS.Data.Noise;
using BitCraft.WorldGeneration_4_0.Resources;
using UnityEngine;

namespace BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions.Resource
{
    public struct X_ResourceBiome
    {
        private int _resourceIndex;
        public int ResourceIndex => _resourceIndex;

        private int _biomeIndex;
        public int BiomeIndex => _biomeIndex;

        private float _chance;
        public float Chance => _chance;

        private Vector2 _noiseThreshold;
        public Vector2 NoiseThreshold => _noiseThreshold;

        private X_NoiseDetails _noise;
        public X_NoiseDetails Noise => _noise;

        public X_ResourceBiome(int resourceIndex, int biomeIndex, ResourceBiome resourceBiome)
        {
            _resourceIndex = resourceIndex;
            _biomeIndex = biomeIndex;
            _chance = resourceBiome.Chance;
            _noiseThreshold = resourceBiome.NoiseThreshold;
            _noise = new X_NoiseDetails(resourceBiome.Noise);
        }

        public void SetNoise(X_NoiseDetails noiseDetails)
        {
            _noise = noiseDetails;
        }
    }
}