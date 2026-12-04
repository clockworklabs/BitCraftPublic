using System;
using System.Collections.Generic;
using Noise;
using UnityEngine;

namespace BitCraft.WorldGeneration_4_0
{
    public static class NoiseHelper
    {
        private static CommonRNG Random { get; } = new CommonRNG(329817290);
        private static OpenSimplex Simplex { get; } = new OpenSimplex(3298172903027438190);
        private static List<Vector2> Offsets { get; } = new List<Vector2>(20);

        private static Vector2 GetOctaveOffset(int index)
        {
            for (var i = Offsets.Count; i <= index; i++)
            {
                var x = Random.Float(-100000, 100000);
                var y = Random.Float(-100000, 100000);

                Offsets.Add(new Vector2(x, y));
            }

            return Offsets[index];
        }

        public static float GetPerlin(float x, float y, float scale, Vector2 offset)
        {
            var sample = new Vector2(x, y) * scale + offset;
            var value = Mathf.PerlinNoise(sample.x, sample.y);

            return Mathf.Clamp(value, 0f, 1f);
        }

        public static float[,] GetMap(int width, int depth, int seed, float scale, int octaves, float persistance, float lacunarity, Vector2 offset)
        {
            var map = new float[width, depth];

            var random = new CommonRNG(seed);
            var offsets = new Vector2[octaves];
            for (var i = 0; i < octaves; i++)
            {
                var x = random.Float(-100000f, 100000f) + offset.x;
                var y = random.Float(-100000f, 100000f) + offset.y;
                offsets[i] = new Vector2(x, y);
            }

            var simplex = new OpenSimplex(seed);

            var hWidth = width * 0.5f;
            var hDepth = depth * 0.5f;

            var min = float.MaxValue;
            var max = float.MinValue;
            for (var x = 0; x < width; x++)
            {
                for (var y = 0; y < depth; y++)
                {
                    float amplitude = 1;
                    float frequency = 1;
                    float height = 0;

                    for (var i = 0; i < octaves; i++)
                    {
                        var sample = new Vector2(x - hWidth, y - hDepth) * scale * frequency + offsets[i];

                        var value = (float)simplex.Evaluate(sample.x, sample.y) * 2 - 1;
                        height += value * amplitude;

                        amplitude *= persistance;
                        frequency *= lacunarity;
                    }

                    min = Math.Min(min, height);
                    max = Math.Max(max, height);

                    map[x, y] = height;
                }
            }

            for (var x = 0; x < width; x++)
            {
                for (var y = 0; y < depth; y++)
                {
                    map[x, y] = Mathf.InverseLerp(min, max, map[x, y]);
                }
            }

            return map;
        }

        public static float Get(
            float x,
            float y,
            float scale,
            int octaves,
            float persistance,
            float lacunarity,
            Vector2 offset,
            bool print
        ) => Get(new Vector2(x, y), scale, octaves, persistance, lacunarity, offset);

        public static float Get(
            Vector2 position,
            float scale,
            int octaves,
            float persistance,
            float lacunarity,
            Vector2 offset
        )
        {
            float amplitude = 1;
            float frequency = 1;
            float height = 0;

            var maxAmplitude = 0f;
            for (var i = 0; i < octaves; i++)
            {
                maxAmplitude += Mathf.Pow(persistance, i);
            }

            for (var i = 0; i < octaves; i++)
            {
                var octaveOffset = GetOctaveOffset(i) + offset;
                var sample = position * scale * frequency + octaveOffset;

                var value = ((float)Simplex.Evaluate(sample.x, sample.y) + 1) * 0.5f;
                height += value * amplitude;

                amplitude *= persistance;
                frequency *= lacunarity;
            }

            height /= maxAmplitude;

            return height;
        }
    }
}