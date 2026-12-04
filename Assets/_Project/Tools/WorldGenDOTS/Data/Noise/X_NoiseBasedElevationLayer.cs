using BitCraft.WorldGeneration_4_0.Biomes;
using UnityEngine;

namespace BitCraft._Project.Tools.WorldGenDOTS.Data.Noise
{
    public struct X_NoiseBasedElevationLayer
    {
        private BiomeDefinition.BlendingMode _blendingMode;
        public BiomeDefinition.BlendingMode BlendingMode => _blendingMode;

        private float _threshold;
        public float Threshold => _threshold;

        private Vector2Int _range;
        public Vector2Int Range => _range;

        private X_NoiseDetails _noise;
        public X_NoiseDetails Noise => _noise;

        public X_NoiseBasedElevationLayer(BiomeDefinition.NoiseBasedElevationLayer layer)
        {
            _blendingMode = layer.BlendingMode;
            _threshold = layer.Threshold;
            _range = layer.Range;
            _noise = new X_NoiseDetails(layer.Noise);
        }

    }
}