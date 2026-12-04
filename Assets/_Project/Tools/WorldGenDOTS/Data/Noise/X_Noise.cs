using System.Runtime.CompilerServices;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Nodes;
using Noise;
using Unity.Collections;
using Unity.Mathematics;

namespace BitCraft._Project.Tools.WorldGenDOTS.Data.Noise
{
    /// <summary>
    /// DOTS translation for <see cref="OpenSimplex"/>
    /// </summary>
    public class X_Noise
    {
        public const double STRETCH_2D = -0.211324865405187; // (1/Math.sqrt(2+1)-1)/2;
        public const double SQUISH_2D = 0.366025403784439; // (Math.sqrt(2+1)-1)/2;
        public const int PSIZE = 2048;
        public const int PMASK = 2047;
        public const double N2 = 7.69084574549313;
        public static NativeArray<double2> Gradients2D;
        public static NativeArray<X_Contribution2> All;
        public static NativeArray<X_Contribution2> Lookup2D;

        public static X_CommonRNG NoiseHelperRNG;
        public static NativeArray<X_NoiseData> NoiseHelperSimplexNoise;
        public static NativeArray<float2> NoiseHelperOctaveOffsets;

        private static bool _initialized;
        public static bool Initialized => _initialized;

        private static bool _initializedViaJobs;
        public static bool InitializedViaJobs => _initializedViaJobs;


        public const long Seed = 3298172903027438190;

        public static void Initialize()
        {
            if (_initialized) return;

            Gradients2D = new NativeArray<double2>(PSIZE, Allocator.Persistent);
            All = new NativeArray<X_Contribution2>(24, Allocator.Persistent);
            Lookup2D = new NativeArray<X_Contribution2>(64, Allocator.Persistent);

            //from NoiseHelper
            NoiseHelperRNG = new X_CommonRNG(329817290);
            NoiseHelperSimplexNoise = new NativeArray<X_NoiseData>(PSIZE, Allocator.Persistent);

            var octaveOffsetCount = 100;
            NoiseHelperOctaveOffsets = new NativeArray<float2>(octaveOffsetCount, Allocator.Persistent);

            //Noise Helper GetOctaveOffset (100 just for insurance);
            for (int i = 0; i < octaveOffsetCount; i++)
            {
                var x = NoiseHelperRNG.Float(-100000, 100000);
                var y = NoiseHelperRNG.Float(-100000, 100000);

                NoiseHelperOctaveOffsets[i] = new float2(x, y);
            }

            _initialized = true;
        }

        /// <summary>
        /// 
        /// </summary>
        public static void MarkInitializedViaJobs()
        {
            _initializedViaJobs = true;
        }

        public static void DisposeContainers()
        {
            if (Gradients2D.IsCreated) Gradients2D.Dispose();
            if (All.IsCreated) All.Dispose();
            if (Lookup2D.IsCreated) Lookup2D.Dispose();
            if (NoiseHelperSimplexNoise.IsCreated) NoiseHelperSimplexNoise.Dispose();
            if (NoiseHelperOctaveOffsets.IsCreated) NoiseHelperOctaveOffsets.Dispose();

            _initialized = false;
            _initializedViaJobs = false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int FastFloor(double x)
        {
            var xi = (int)x;
            return x < xi ? xi - 1 : xi;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double Evaluate(double x, double y, int startIndex, NativeArray<X_NoiseData> simplexNoise,
            NativeArray<X_Contribution2> lookup2D, NativeArray<X_Contribution2> all)
        {
            var stretchOffset = (x + y) * STRETCH_2D;
            var xs = x + stretchOffset;
            var ys = y + stretchOffset;

            var xsb = FastFloor(xs);
            var ysb = FastFloor(ys);

            var xins = xs - xsb;
            var yins = ys - ysb;

            var inSum = xins + yins;

            var squishOffsetIns = inSum * SQUISH_2D;
            var dx0 = xins + squishOffsetIns;
            var dy0 = yins + squishOffsetIns;

            var hash =
                (int)(xins - yins + 1) |
                (int)(inSum) << 1 |
                (int)(inSum + yins) << 2 |
                (int)(inSum + xins) << 4;

            var c = lookup2D[hash];

            var value = 0.0;
            // var index = 0;
            while (true)
            {
                var dx = dx0 + c.dx;
                var dy = dy0 + c.dy;
                var attn = 2 - dx * dx - dy * dy;
                if (attn > 0)
                {
                    var px = xsb + c.xsb;
                    var py = ysb + c.ysb;

                    var permIndex = startIndex + (px & PMASK);
                    var noiseDataPerm = simplexNoise[permIndex];

                    var permGrad2Index = noiseDataPerm.Perm ^ (py & PMASK);
                    var grad = simplexNoise[startIndex + permGrad2Index].PermGrad2;
                    var valuePart = grad.x * dx + grad.y * dy;

                    attn *= attn;
                    value += attn * attn * valuePart;
                }

                // index++;
                if (c.Next < 0) break;

                c = /*c.Next < 0 ? null :*/ all[c.Next];
            }

            return value;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void CreateSimplex(NativeArray<X_NoiseData> simplexNoise, long seed, int indexStart,
            NativeArray<double2> gradients2D)
        {
            var source = new NativeArray<short>(PSIZE, Allocator.Temp);
            for (var i = 0; i < PSIZE; i++)
            {
                source[i] = (short)i;
            }

            for (var i = PSIZE - 1; i >= 0; i--)
            {
                seed = seed * 6364136223846793005L + 1442695040888963407L;
                var r = (int)((seed + 31) % (i + 1));
                if (r < 0)
                {
                    r += (i + 1);
                }

                var perm = source[r];
                var permGrad2 = gradients2D[perm];
                var noiseData = new X_NoiseData(perm, permGrad2);

                simplexNoise[indexStart + i] = noiseData;
                source[r] = source[i];
            }

            source.Dispose();
        }

        /// <summary>
        /// DOTS translation for NoiseHelper.Get()
        /// </summary>
        /// <param name="position"></param>
        /// <param name="scale"></param>
        /// <param name="octaves"></param>
        /// <param name="persistence"></param>
        /// <param name="lacunarity"></param>
        /// <param name="offset"></param>
        /// <param name="simplexNoise"></param>
        /// <param name="lookup2D"></param>
        /// <param name="all"></param>
        /// <param name="octaveOffsets"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Get(float2 position, float scale, int octaves, float persistence,
            float lacunarity, float2 offset, NativeArray<X_NoiseData> simplexNoise,
            NativeArray<X_Contribution2> lookup2D, NativeArray<X_Contribution2> all,
            NativeArray<float2> octaveOffsets)
        {
            var amplitude = 1f;
            var frequency = 1f;
            var height = 0f;
            var maxAmplitude = 0f;

            for (var i = 0; i < octaves; i++)
            {
                maxAmplitude += math.pow(persistence, i);

                var octaveOffset = octaveOffsets[i] + offset;
                var sample = position * scale * frequency + octaveOffset;

                var value = ((float)Evaluate(sample.x, sample.y, 0, simplexNoise, lookup2D, all) + 1) * 0.5f;
                height += value * amplitude;

                amplitude *= persistence;
                frequency *= lacunarity;
            }

            height /= maxAmplitude;

            return height;
        }

    }
}