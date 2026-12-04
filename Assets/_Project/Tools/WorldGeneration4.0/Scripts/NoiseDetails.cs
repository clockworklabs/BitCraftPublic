using UnityEngine;

namespace BitCraft.WorldGeneration_4_0
{
    [System.Serializable]
    public struct NoiseDetails
    {
        [SerializeField]
        public Seed _seed;
        public int Seed => _seed.Value;

        [SerializeField, Range(0f, 1)]
        private float _scale;

        public float Scale => _scale;

        [SerializeField, Range(1, 25)]
        private int _octaves;

        public int Octaves => _octaves;

        [SerializeField, Range(0f, 1f)]
        private float _persistance;

        public float Persistance => _persistance;

        [SerializeField, Range(0f, 25)]
        private float _lacunarity;

        public float Lacunarity => _lacunarity;

        private int _usedSeed;
        public int UsedSeed => _usedSeed;

        private Vector2 _offset;
        public Vector2 Offset => _offset;
        public static NoiseDetails Create()
        {
            return new NoiseDetails()
            {
                _scale = 0.02f,
                _octaves = 3,
                _persistance = 0.5f,
                _lacunarity = 2f
            };
        }

        public Vector2 GetOffset(float minMaxValue)
        {
            if (_usedSeed == _seed.Value)
            {
                return _offset;
            }

            var random = new CommonRNG(_seed.Value);
            _usedSeed = _seed.Value;
            _offset = new Vector2(random.Float(-minMaxValue, minMaxValue), random.Float(-minMaxValue, minMaxValue));

            return _offset;
        }


    }
}