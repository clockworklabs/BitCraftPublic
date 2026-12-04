using BitCraft._Project.Tools.WorldGenDOTS.Data.Nodes;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Noise;
using Noise;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace BitCraft._Project.Tools.WorldGenDOTS.Jobs
{
    public class X_OpenSimplexJobs
    {
        /// <summary>
        /// DOTS translation of the <see cref="OpenSimplex"/> static initialization.
        /// </summary>
        [BurstCompile]
        public struct InitializeOpenSimplexJob : IJob
        {
            public NativeArray<double2> Gradients2D;
            public NativeArray<X_Contribution2> All;
            public NativeArray<X_Contribution2> Lookup2D;

            public void Execute()
            {
                var grad2 = new NativeArray<double2>(24, Allocator.Temp);
                grad2[0] = new double2(0.130526192220052, 0.99144486137381);
                grad2[1] = new double2(0.38268343236509, 0.923879532511287);
                grad2[2] = new double2(0.608761429008721, 0.793353340291235);
                grad2[3] = new double2(0.793353340291235, 0.608761429008721);
                grad2[4] = new double2(0.923879532511287, 0.38268343236509);
                grad2[5] = new double2(0.99144486137381, 0.130526192220051);
                grad2[6] = new double2(0.99144486137381, -0.130526192220051);
                grad2[7] = new double2(0.923879532511287, -0.38268343236509);
                grad2[8] = new double2(0.793353340291235, -0.60876142900872);
                grad2[9] = new double2(0.608761429008721, -0.793353340291235);
                grad2[10] = new double2(0.38268343236509, -0.923879532511287);
                grad2[11] = new double2(0.130526192220052, -0.99144486137381);
                grad2[12] = new double2(-0.130526192220052, -0.99144486137381);
                grad2[13] = new double2(-0.38268343236509, -0.923879532511287);
                grad2[14] = new double2(-0.608761429008721, -0.793353340291235);
                grad2[15] = new double2(-0.793353340291235, -0.608761429008721);
                grad2[16] = new double2(-0.923879532511287, -0.38268343236509);
                grad2[17] = new double2(-0.99144486137381, -0.130526192220052);
                grad2[18] = new double2(-0.99144486137381, 0.130526192220051);
                grad2[19] = new double2(-0.923879532511287, 0.38268343236509);
                grad2[20] = new double2(-0.793353340291235, 0.608761429008721);
                grad2[21] = new double2(-0.608761429008721, 0.793353340291235);
                grad2[22] = new double2(-0.38268343236509, 0.923879532511287);
                grad2[23] = new double2(-0.130526192220052, 0.99144486137381);

                var grad2Length = grad2.Length;

                for (int i = 0; i < grad2Length; i++)
                {
                    var grad2i = grad2[i] / X_Noise.N2;
                    grad2[i] = grad2i;
                }

                for (var i = 0; i < X_Noise.PSIZE; i++)
                {
                    Gradients2D[i] = grad2[i % grad2Length];
                }

                var baseSet0 = new NativeArray<int>(9, Allocator.Temp);
                baseSet0[0] = 1; baseSet0[1] = 1; baseSet0[2] = 0;
                baseSet0[3] = 1; baseSet0[4] = 0; baseSet0[5] = 1;
                baseSet0[6] = 0; baseSet0[7] = 0; baseSet0[8] = 0;
                //new[] { 1, 1, 0, 1, 0, 1, 0, 0, 0 }

                var baseSet1 = new NativeArray<int>(9, Allocator.Temp);
                baseSet1[0] = 1; baseSet1[1] = 1; baseSet1[2] = 0;
                baseSet1[3] = 1; baseSet1[4] = 0; baseSet1[5] = 1;
                baseSet1[6] = 2; baseSet1[7] = 1; baseSet1[8] = 1;
                //{ 1, 1, 0, 1, 0, 1, 2, 1, 1 }

                // var base2D = new[] { new[] { 1, 1, 0, 1, 0, 1, 0, 0, 0 }, new[] { 1, 1, 0, 1, 0, 1, 2, 1, 1 } };

                var p2D = new NativeArray<int>(24, Allocator.Temp);
                p2D[0] = 0; p2D[1] = 0; p2D[2] = 1;
                p2D[3] = -1; p2D[4] = 0; p2D[5] = 0;
                p2D[6] = -1; p2D[7] = 1; p2D[8] = 0;
                p2D[9] = 2; p2D[10] = 1; p2D[11] = 1;
                p2D[12] = 1; p2D[13] = 2; p2D[14] = 2;
                p2D[15] = 0; p2D[16] = 1; p2D[17] = 2;
                p2D[18] = 0; p2D[19] = 2; p2D[20] = 1;
                p2D[21] = 0; p2D[22] = 0; p2D[23] = 0;
                //{ 0, 0, 1, -1, 0, 0, -1, 1, 0, 2, 1, 1, 1, 2, 2, 0, 1, 2, 0, 2, 1, 0, 0, 0 };

                var lookupPairs2D = new NativeArray<int>(24, Allocator.Temp);
                lookupPairs2D[0] = 0; lookupPairs2D[1] = 1; lookupPairs2D[2] = 1;
                lookupPairs2D[3] = 0; lookupPairs2D[4] = 4; lookupPairs2D[5] = 1;
                lookupPairs2D[6] = 17; lookupPairs2D[7] = 0; lookupPairs2D[8] = 20;
                lookupPairs2D[9] = 2; lookupPairs2D[10] = 21; lookupPairs2D[11] = 2;
                lookupPairs2D[12] = 22; lookupPairs2D[13] = 5; lookupPairs2D[14] = 23;
                lookupPairs2D[15] = 5; lookupPairs2D[16] = 26; lookupPairs2D[17] = 4;
                lookupPairs2D[18] = 39; lookupPairs2D[19] = 3; lookupPairs2D[20] = 42;
                lookupPairs2D[21] = 4; lookupPairs2D[22] = 43; lookupPairs2D[23] = 3;
                // {0, 1, 1, 0, 4, 1, 17, 0, 20, 2, 21, 2, 22, 5, 23, 5, 26, 4, 39, 3, 42, 4, 43, 3 };

                var p2DLength = 6;//p2D.Length / 4;
                var contributions2D = new NativeArray<X_Contribution2>(p2DLength, Allocator.Temp);
                var currentIndex = -1;
                for (int i = 0; i < p2D.Length; i += 4)
                {
                    var p2Di = p2D[i];
                    var baseSet = p2Di == 0 ? baseSet0 : baseSet1;

                    var previousIndex = -1;
                    for (int j = 0; j < baseSet.Length; j += 3)
                    {
                        currentIndex++;
                        var current = new X_Contribution2(baseSet[j], baseSet[j + 1], baseSet[j + 2]);
                        All[currentIndex] = current;
                        if (previousIndex < 0)
                        {
                            // contributions2D[i / 4] = current;
                        }
                        else
                        {
                            //set next of previous to current
                            var allPrevJ = All[previousIndex];
                            allPrevJ.Next = currentIndex;
                            All[previousIndex] = allPrevJ;
                        }

                        previousIndex = currentIndex;
                    }

                    currentIndex++;
                    All[currentIndex] = new X_Contribution2(p2D[i + 1], p2D[i + 2], p2D[i + 3]);

                    //set next of previous index to current index
                    var allPrev = All[previousIndex];
                    allPrev.Next = currentIndex;
                    All[previousIndex] = allPrev;
                }

                for (int i = 0; i < contributions2D.Length; i++)
                {
                    var allIndex = i * 4;
                    var allC = All[allIndex];
                    contributions2D[i] = allC;
                }

                for (int i = 0; i < lookupPairs2D.Length; i += 2)
                {
                    Lookup2D[lookupPairs2D[i]] = contributions2D[lookupPairs2D[i + 1]];
                }

                baseSet0.Dispose();
                baseSet1.Dispose();
                grad2.Dispose();
                lookupPairs2D.Dispose();
                contributions2D.Dispose();
                p2D.Dispose();
            }
        }

        /// <summary>
        /// DOTS translation of the new OpenSimplex() for each land shape
        /// </summary>
        [BurstCompile]
        public struct CreateOpenSimplexesJob : IJobParallelFor
        {
            [ReadOnly] public NativeArray<long> Seeds;
            [ReadOnly] public NativeArray<double2> Gradients2D;

            [NativeDisableParallelForRestriction] public NativeArray<X_NoiseData> SimplexNoise;

            public void Execute(int index)
            {
                var seed = Seeds[index];
                var indexStart = X_Noise.PSIZE * index;

                X_Noise.CreateSimplex(SimplexNoise, seed, indexStart, Gradients2D);
            }
        }

        /// <summary>
        /// DOTS translation of the new OpenSimplex() for each land shape
        /// </summary>
        [BurstCompile]
        public struct CreateOpenSimplexJob : IJob
        {
            [ReadOnly] public long Seed;
            [ReadOnly] public NativeArray<double2> Gradients2D;

            [NativeDisableParallelForRestriction] public NativeArray<X_NoiseData> SimplexNoise;

            public void Execute()
            {
                X_Noise.CreateSimplex(SimplexNoise, Seed, 0, Gradients2D);
            }
        }
    }
}