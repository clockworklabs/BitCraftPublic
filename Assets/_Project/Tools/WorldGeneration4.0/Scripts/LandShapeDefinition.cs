using lisandroct.Core.Random;
using UnityEngine;

namespace BitCraft.WorldGeneration_4_0.Shapes
{
    [CreateAssetMenu(fileName = "NewLandShape", menuName = "BitCraft/World Generation 4.0/Land Shape")]
    public class LandShapeDefinition : ScriptableObject, ISerializationCallbackReceiver
    {
        [SerializeField]
        private RectInt _bounds = new RectInt(0, 0, 3072, 3072);

        public RectInt Bounds => _bounds;

        [SerializeField]
        private NoiseDetails _noise = NoiseDetails.Create();

        public NoiseDetails Noise => _noise;

        [SerializeField]
        private float _landThreshold = 0.35f;

        public float LandThreshold => _landThreshold;

        private bool Dirty { get; set; } = true;
        private int Step { get; set; }
        public bool[,] Water { get; set; }
        public float[,] NoiseMap { get; set; }

        void ISerializationCallbackReceiver.OnBeforeSerialize() { }

        void ISerializationCallbackReceiver.OnAfterDeserialize()
        {
            Dirty = true;
        }

        private void Compute(int step)
        {
            if (!Dirty && Step == step)
            {
                return;
            }

            Dirty = false;

            Step = step;

            var width = Bounds.width / step;
            var depth = Bounds.height / step;

            Water = new bool[width, depth];
            NoiseMap = NoiseHelper.GetMap(width, depth, _noise.Seed, _noise.Scale * step, _noise.Octaves, _noise.Persistance, _noise.Lacunarity, _noise.GetOffset(20000f));

            var circleRatio = 0.8f;
            var hWidth = width * 0.5f;
            var hDepth = depth * 0.5f;
            var invRadiusWidth = 1 / (hWidth * circleRatio);
            var invRadiusDepth = 1 / (hDepth * circleRatio);

            var invHalfWidth = 1 / (hWidth);
            var invHalfDepth = 1 / (hDepth);
            // NOTE: IF YOU EDIT THIS CODE YOU MUST ALSO EDIT X_ComputeTerrainTypeJobs.cs PopulateLandShapeMapWithTerrainTypes() or the painting will not match the generation

            for (var i = 0; i < width; i++)
            {
                for (var j = 0; j < depth; j++)
                {
                    var x = i - hWidth;
                    var y = j - hDepth;
                    var dx = x * invRadiusWidth;
                    var dy = y * invRadiusDepth;
                    var sqrDistance = dx * dx + dy * dy;

                    var dx1 = x * invHalfWidth;
                    var dy1 = y * invHalfDepth;
                    var invSqrDistanceToCenter = dx1 * dx1 + dy1 * dy1;

                    //var n = NoiseMap[i, j] - 0.4f * sqrDistance;
                    var n = (NoiseMap[i, j] - 0.4f * sqrDistance) * (1 - Mathf.Pow(Mathf.Clamp01(invSqrDistanceToCenter), 6));

                    if (n < LandThreshold)
                    {
                        Water[i, j] = true;
                        NoiseMap[i, j] = Mathf.InverseLerp(0, LandThreshold, n);
                    }
                    else
                    {
                        Water[i, j] = false;
                        NoiseMap[i, j] = Mathf.InverseLerp(LandThreshold, 1, n);
                    }
                }
            }
        }

        public bool IsWater(int step, float x, float y)
        {
            Compute(step);

            var i = Mathf.RoundToInt(x - Bounds.xMin) / step;
            var j = Mathf.RoundToInt(y - Bounds.yMin) / step;

            if (i < 0 || i >= Water.GetLength(0) || j < 0 || j >= Water.GetLength(1))
            {
                return true;
            }

            return Water[i, j];
        }

        public bool IsWater(int step, Vector2 position) => IsWater(step, position.x, position.y);

        public float Get(int step, float x, float y)
        {
            Compute(step);

            var i = Mathf.RoundToInt(x - Bounds.xMin) / step;
            var j = Mathf.RoundToInt(y - Bounds.yMin) / step;

            if (i < 0 || i >= NoiseMap.GetLength(0) || j < 0 || j >= NoiseMap.GetLength(1))
            {
                return 0;
            }

            return NoiseMap[i, j];
        }

        public float Get(int step, Vector2 position) => Get(step, position.x, position.y);
    }
}