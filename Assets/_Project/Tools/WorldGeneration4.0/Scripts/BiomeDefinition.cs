using BitCraft.Tools;
using lisandroct.Core.Utils;
using UnityEngine;
using UnityEngine.Serialization;

namespace BitCraft.WorldGeneration_4_0.Biomes
{
    [CreateAssetMenu(fileName = "NewBiome", menuName = "BitCraft/World Generation 4.0/Biome")]
    public class BiomeDefinition : ScriptableObject
    {
        [SerializeField]
        private Color _debugColor = Color.yellow;

        public Color DebugColor => _debugColor;

        [SerializeField]
        private HexTerrainLayer _layer;

        public HexTerrainLayer Layer => _layer;

        [Header("Elevation Settings")]
        [SerializeField]
        private AnimationCurve _distanceToSeaCurve = AnimationCurve.Linear(0, 0, 1, 0);

        public AnimationCurve DistanceToSeaCurve => _distanceToSeaCurve;

        [FormerlySerializedAs("_elevationCurve")]
        [SerializeField]
        private AnimationCurve _distanceToBiomesCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

        public AnimationCurve DistanceToBiomesCurve => _distanceToBiomesCurve;

        [SerializeField]
        private int _transitionLength = 2;

        public int TransitionLength => _transitionLength;

        [SerializeField]
        private AnimationCurve _noiseSeaMultiplier = AnimationCurve.Linear(0, 0, 1, 1);

        public AnimationCurve NoiseSeaMultiplier => _noiseSeaMultiplier;

        [SerializeField]
        private NoiseBasedElevationLayer[] _noiseBasedElevationLayers;

        public NoiseBasedElevationLayer[] NoiseBasedElevationLayers => _noiseBasedElevationLayers;

        [SerializeField]
        [Range(0, 32767)]
        private short _maxLakeDepth;

        public short MaxLakeDepth => _maxLakeDepth;

        [SerializeField]
        private bool _terracing = true;

        public bool Terracing => _terracing;

        public int GrassDensity => _layer.GrassDensity;

        [Header("Lake & River Settings")]
        [SerializeField]
        private NoiseDetails _lakeNoise = NoiseDetails.Create();

        public NoiseDetails LakeNoise => _lakeNoise;

        [SerializeField]
        [Range(0f, 1f)]
        private float _lakeNoiseThreshold = 0.5f;

        public float LakeNoiseThreshold => _lakeNoiseThreshold;

        [SerializeField]
        [Range(1, 32767)]
        private short _lakeDepthMultiplier = 1;

        public short LakeDepthMultiplier => _lakeDepthMultiplier;

        [SerializeField]
        [Range(0f, 1f)]
        private float _lakeDepthSmoothing;

        public float LakeDepthSmoothing => _lakeDepthSmoothing;

        [SerializeField]
        private bool _lakeSeaBarriers;

        public bool LakeSeaBarriers => _lakeSeaBarriers;

        [SerializeField]
        private RiverGenerationSettings _riverGenerationSettings;

        public RiverGenerationSettings RiverGenerationSettings => _riverGenerationSettings;

        private Vector2Int _noiseBasedElevationLayersMinMaxRange;
        public Vector2Int NoiseBasedElevationLayersMinMaxRange => _noiseBasedElevationLayersMinMaxRange;

        private void OnValidate()
        {
            _noiseBasedElevationLayersMinMaxRange = GetNoiseBasedElevationLayersMinMaxRange();
        }

        private Vector2Int GetNoiseBasedElevationLayersMinMaxRange()
        {
            if (_noiseBasedElevationLayers == null || _noiseBasedElevationLayers.Length == 0)
            {
                return Vector2Int.zero;
            }

            var minMaxRange = _noiseBasedElevationLayers[0].Range;

            for (var i = 1; i < _noiseBasedElevationLayers.Length; i++)
            {
                var layer = _noiseBasedElevationLayers[i];
                minMaxRange.x = Mathf.Min(minMaxRange.x, layer.Range.x);
                minMaxRange.y = Mathf.Max(minMaxRange.y, layer.Range.y);
            }

            return minMaxRange;
        }

        public float GetNormalizedNoise(float x, float y)
        {
            if (_noiseBasedElevationLayers == null || _noiseBasedElevationLayers.Length == 0)
            {
                return 1f;
            }

            return Mathf.InverseLerp(_noiseBasedElevationLayersMinMaxRange.x, _noiseBasedElevationLayersMinMaxRange.y, GetElevationFromNoiseLayers(x, y));
        }

        public float GetElevationFromNoiseLayers(float x, float y)
        {
            if (_noiseBasedElevationLayers == null || _noiseBasedElevationLayers.Length == 0)
            {
                return 0f;
            }

            var totalElevation = 0f;
            var divisor = 0;

            for (var i = 0; i < _noiseBasedElevationLayers.Length; i++)
            {
                var layer = _noiseBasedElevationLayers[i];
                var noise = NoiseHelper.Get(new Vector2(x, y), layer.Noise.Scale, layer.Noise.Octaves, layer.Noise.Persistance, layer.Noise.Lacunarity, layer.Noise.GetOffset(100000f));

                if (i > 0 && noise < layer.Threshold)
                {
                    continue;
                }

                var normalizedNoise = Mathf.InverseLerp(layer.Threshold, 1f, noise);
                var elevation = normalizedNoise.Map(0, 1, layer.Range.x, layer.Range.y);

                switch (layer.BlendingMode)
                {
                    case BlendingMode.Add:
                        totalElevation += elevation;
                        divisor++;
                        break;
                    case BlendingMode.Override:
                        totalElevation = elevation;
                        divisor = 1;
                        break;
                    default:
                        throw new System.ArgumentOutOfRangeException();
                }
            }

            return totalElevation / divisor;
        }

        public float GetLakeNoise(float x, float y) => NoiseHelper.Get(new Vector2(x, y), LakeNoise.Scale, LakeNoise.Octaves, LakeNoise.Persistance, LakeNoise.Lacunarity, LakeNoise.GetOffset(100000f));

        [System.Serializable]
        public class NoiseBasedElevationLayer
        {
            public BlendingMode BlendingMode => _blendingMode;
            public float Threshold => _threshold;
            public Vector2Int Range => _range;
            public NoiseDetails Noise => _noise;

            #region SerializeFields

            [SerializeField]
            private BlendingMode _blendingMode = BlendingMode.Override;

            [SerializeField, Range(0f, 1f)]
            private float _threshold;

            [SerializeField]
            [MinMax(-32768, 32767)]
            private Vector2Int _range;

            [SerializeField]
            private NoiseDetails _noise = NoiseDetails.Create();

            #endregion
        }

        public enum BlendingMode
        {
            Add,
            Override
        }
    }
}