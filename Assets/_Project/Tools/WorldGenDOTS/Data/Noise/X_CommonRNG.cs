using System.Runtime.CompilerServices;

namespace BitCraft._Project.Tools.WorldGenDOTS.Data.Noise
{
    /// <summary>
    /// DOTS translation of <see cref="CommonRNG"/>
    /// </summary>
    public struct X_CommonRNG
    {
        private readonly int seed;

        public ulong x, y;

        public X_CommonRNG(int seed)
        {
            this.seed = seed;
            x = y = 0;

            Reset();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public unsafe void Reset()
        {
            var s = seed;

            x = (ulong)(*(uint*)(&s));
            y = (ulong)(*(uint*)(&s)) ^ 8943154768516357321;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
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

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public unsafe double NextDouble01()
        {
            var val = Next();
            val = (1023ul << 52) | (val & 0xfffffffffffff);
            return *(double*)(&val) - 1.0;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Range(int min, int max) => (int)((long)(Next() % (ulong)(max - min)) + min);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float Range(float min, float max) => (float)(NextDouble01() * (max - min) + min);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Int(int max) => Range(0, max);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Int(int min, int max) => Range(min, max);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float Float(float max) => Range(0, max);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float Float(float min, float max) => Range(min, max);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Bool(float chance) => Bool((double)chance);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Bool(double chance) => NextDouble01() < chance;
    }
}