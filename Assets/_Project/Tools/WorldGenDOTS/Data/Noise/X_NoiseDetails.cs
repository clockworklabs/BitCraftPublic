using BitCraft._Project.Tools.WorldGenDOTS.Utilities;
using BitCraft.WorldGeneration_4_0;
using UnityEngine;
using Random = Unity.Mathematics.Random;

namespace BitCraft._Project.Tools.WorldGenDOTS.Data.Noise
{
    public struct X_NoiseDetails
    {
        private Seed _seed;
        public int Seed => _seed.Value;

        private float _scale;
        public float Scale => _scale;

        private int _octaves;
        public int Octaves => _octaves;

        private float _persistance;
        public float Persistance => _persistance;

        private float _lacunarity;
        public float Lacunarity => _lacunarity;

        private int _usedSeed;
        private Vector2 _offset;

        public X_NoiseDetails(NoiseDetails noise)
        {
            _seed = noise._seed;
            _scale = noise.Scale;
            _octaves = noise.Octaves;
            _persistance = noise.Persistance;
            _lacunarity = noise.Lacunarity;
            _usedSeed = noise.UsedSeed;
            _offset = noise.Offset;
        }

        public static X_NoiseDetails Create()
        {
            return new X_NoiseDetails()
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

            var random = new X_CommonRNG(_seed.Value);
            _usedSeed = _seed.Value;
            _offset = new Vector2(random.Float(-minMaxValue, minMaxValue), random.Float(-minMaxValue, minMaxValue));

            return _offset;
        }
    }
}