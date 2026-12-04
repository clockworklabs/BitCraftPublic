using UnityEngine;

namespace BitCraft.WorldGeneration_4_0.Shapes
{
    public class WorldMapDefinition : ScriptableObject
    {
        [SerializeField]
        [Range(5, 256)]
        private int _debugStep = 10;
        public int DebugStep => _debugStep;

        [SerializeField]
        private LandShapeDefinition[] _shapes;
        public LandShapeDefinition[] Shapes => _shapes;

        public bool IsWater(Vector2 position, bool debug = false) => IsWater(debug ? DebugStep : WorldDefinition.Step, position);
        public float GetNoise(Vector2 position, bool debug = false) => GetNoise(debug ? DebugStep : WorldDefinition.Step, position);

        private bool IsWater(int step, Vector2 position)
        {
            if (Shapes == null || Shapes.Length == 0)
            {
                return true;
            }

            for (int i = 0, n = Shapes.Length; i < n; i++)
            {
                var shape = Shapes[i];
                if (shape == null)
                {
                    continue;
                }
                if (!shape.IsWater(step, position))
                {
                    return false;
                }
            }

            return true;
        }

        private float GetNoise(int step, Vector2 position)
        {
            if (Shapes == null || Shapes.Length == 0)
            {
                return 0;
            }

            var water = IsWater(step, position);

            var noise = 0f;
            for (int i = 0, n = Shapes.Length; i < n; i++)
            {
                var shape = Shapes[i];
                if (shape == null)
                {
                    continue;
                }
                if (water != shape.IsWater(step, position))
                {
                    continue;
                }

                noise = Mathf.Max(noise, shape.Get(step, position));
            }

            return noise;
        }
    }
}