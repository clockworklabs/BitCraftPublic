using System;
using UnityEngine;

namespace BitCraft
{
    /// <summary>
    /// RNG with shared implementation between Unity and Rust
    /// </summary>
    public class CommonRNG
    {
        private readonly int seed;

        public ulong x, y;

        public CommonRNG() : this((int)DateTime.Now.Ticks) { }

        public CommonRNG(int seed)
        {
            this.seed = seed;

            Reset();
        }

        public unsafe void Reset()
        {
            var seed = this.seed;

            x = (ulong)(*(uint*)(&seed));
            y = (ulong)(*(uint*)(&seed)) ^ 8943154768516357321;
        }

        public ulong Next()
        {
            var t = x;
            var s = y;
            x = s;
            t ^= t << 23;
            t ^= t >> 18;
            t ^= s ^ (s >> 5);
            y = t;

            return t + s;
        }

        public unsafe double NextDouble01()
        {
            var val = Next();
            val = (1023ul << 52) | (val & 0xfffffffffffff);
            return *(double*)(&val) - 1.0;
        }

        public int Range(int min, int max) => (int)((long)(Next() % (ulong)(max - min)) + min);
        public float Range(float min, float max) => (float)(NextDouble01() * (max - min) + min);

        public int Int(int max) => Range(0, max);
        public int Int(int min, int max) => Range(min, max);

        public float Float(float max) => Range(0, max);
        public float Float(float min, float max) => Range(min, max);

        public bool Bool(float chance) => Bool((double)chance);
        public bool Bool(double chance) => NextDouble01() < chance;
    }
}