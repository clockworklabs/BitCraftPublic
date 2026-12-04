using BitCraft._Project.Tools.WorldGenDOTS.Data.Managed;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Noise;
using BitCraft._Project.Tools.WorldGenDOTS.Enumerations;
using BitCraft._Project.Tools.WorldGenDOTS.Jobs;
using BitCraft._Project.Tools.WorldGenDOTS.Utilities;
using BitCraft.WorldGeneration_4_0;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace BitCraft._Project.Tools.WorldGenDOTS.Tests
{
    public partial class X_WorldGenTests
    {
        /// <summary>
        /// 
        /// </summary>
        public bool ComputeTerrainTypes(bool externalTest = false)
        {
            if (WorldDefinition == null) return false;

            _testing = true;

            Reset();

            InitializeTest("Compute Terrain Types");

            if (Generate_Managed)
            {
                //MANAGED
                StartTest_Managed();

                var terrainWidth = WorldDefinition.TerrainChunkWidth * WorldDefinition.Size.x;
                var terrainDepth = WorldDefinition.TerrainChunkHeight * WorldDefinition.Size.y;
                TerrainGraph = new HexGraph<WorldGraph.TerrainNode>(terrainWidth, terrainDepth);

                WorldGraph.ComputeTerrainTypes(WorldDefinition, TerrainGraph);

                EndTest_Managed();
            }

            //DOTS
            StartTest_DOTS();

            if (WorldGenInfo != null)
            {
                WorldGenInfo.Dispose();
            }
            WorldGenInfo = new X_WorldGenInfo(WorldDefinition);
            WorldGenInfo.Initialize(WorldDefinitionStep);

            var seeds = WorldGenInfo.LandShapeSeeds;
            var landShapeIndexStarts = WorldGenInfo.LandShapeAreaIndexStarts;

            var landShapeLength = WorldGenInfo.LandShapesLength;
            var terrainNodesLength = WorldGenInfo.TerrainNodesLength;
            var batchSize = ParallelForBatchSize;

            //create noise helper simplex noise
            new X_OpenSimplexJobs.CreateOpenSimplexJob()
            {
                SimplexNoise = X_Noise.NoiseHelperSimplexNoise,
                Gradients2D = X_Noise.Gradients2D,
                Seed = X_Noise.Seed,
            }.Schedule().Complete();

            //create simplexes
            new X_OpenSimplexJobs.CreateOpenSimplexesJob()
            {
                SimplexNoise = WorldGenInfo.SimplexNoise,
                Gradients2D = X_Noise.Gradients2D,
                Seeds = seeds,
            }.Schedule(landShapeLength, batchSize).Complete();

            //populate noise maps
            new X_TerrainGraphJobs.GetLandShapeNoiseMapJob()
            {
                LandShapeDefinitions = WorldGenInfo.LandShapeDefinitions,
                NoiseMaps = WorldGenInfo.NoiseMaps,
                SimplexNoise = WorldGenInfo.SimplexNoise,
                All = X_Noise.All,
                Lookup2D = X_Noise.Lookup2D,
                Step = WorldDefinitionStep,
            }.Schedule(landShapeLength, batchSize).Complete();

            new X_ComputeTerrainTypeJobs.PopulateLandShapeMapsWithTerrainTypes()
            {
                LandShapeDefinitions = WorldGenInfo.LandShapeDefinitions,
                NoiseMaps = WorldGenInfo.NoiseMaps,
                LandShapeWaterMaps = WorldGenInfo.LandShapeWaterMaps,
                LandShapeNoiseMaps = WorldGenInfo.LandShapeNoiseMaps,
            }.Schedule(landShapeLength, batchSize).Complete();

            new X_TerrainGraphJobs.InitializeTerrainNodes()
            {
                Step = WorldDefinitionStep,
                LandShapeWaterMaps = WorldGenInfo.LandShapeWaterMaps,
                TerrainNodes = WorldGenInfo.TerrainNodes,
                LandShapes = WorldGenInfo.LandShapeDefinitions,
                TerrainWidth = WorldGenInfo.TerrainWidth,
                LandShapeAreaSum = WorldGenInfo.LandShapeAreaSum,
                LandShapesLength = WorldGenInfo.LandShapesLength,
                BiomesMapStep = BiomesMapDefinitionStep,
                BiomesMapValues = WorldGenInfo.BiomesMapValues,
            }.Schedule(terrainNodesLength, batchSize).Complete();

            new X_ComputeTerrainTypeJobs.FloodFillSetTerrainNodeTypeJob()
            {
                Type_Filter = X_NodeType.Lake,
                Type_Set = X_NodeType.Sea,
                TerrainNodes = WorldGenInfo.TerrainNodes,
                TerrainWidth = WorldGenInfo.TerrainWidth,
                TerrainDepth = WorldGenInfo.TerrainDepth,
                OriginIndex = 0,
                TerrainNodesLength = WorldGenInfo.TerrainNodesLength
            }.Schedule().Complete();

            EndTest_DOTS();

            //not testing anymore
            if (!externalTest)
            {
                CompleteTest();
            }

            //verify data
            if (!externalTest && VerifyData)
            {
                var correctCount = 0;
                var correctNoiseCount = 0;

                // for (int i = 0; i < TerrainGraph.Count; i++)
                // {
                //     var node = TerrainGraph.Get(i);
                //     var xnode = WorldGenInfo.TerrainNodes[i];
                //
                //     if (node.Coordinates != xnode.Coordinates)
                //     {
                //         Debug.Log(node.Coordinates + " != " + xnode.Coordinates);
                //     }
                // }

                for (int i = 0; i < WorldDefinition.WorldMap.Shapes.Length; i++)
                {
                    var shape = WorldDefinition.WorldMap.Shapes[i];
                    var xshape = WorldGenInfo.LandShapeDefinitions[i];
                    var widthNoise = xshape.WidthStep;
                    var indexStart = xshape.AreaStartIndex;

                    for (int j = 0; j < shape.NoiseMap.GetLength(0); j++)
                    {
                        for (int k = 0; k < shape.NoiseMap.GetLength(1); k++)
                        {
                            var mapIndex = indexStart + X_MathUtils.ConvertTo1D(j, k, widthNoise);
                            var xnoiseVal = WorldGenInfo.LandShapeNoiseMaps[mapIndex];
                            var noiseVal = shape.NoiseMap[j, k];
                            var isCorrect = math.abs(noiseVal - xnoiseVal) < .001f;
                            if (isCorrect)
                            {
                                correctNoiseCount++;
                            }

                            if (!isCorrect)
                            {
                                Debug.Log("(" + j + ", " + k + "): " + noiseVal + " != " + xnoiseVal);
                            }
                            // Debug.Assert(isCorrect,
                            //     "(" + j + ", " + k + "): " + noiseVal + " != " + xnoiseVal);
                        }
                    }

                    //check water
                    var widthWater = shape.Water.GetLength(0);
                    for (int j = 0; j < widthWater; j++)
                    {
                        for (int k = 0; k < shape.Water.GetLength(1); k++)
                        {
                            var mapIndex = indexStart + X_MathUtils.ConvertTo1D(j, k, widthWater);
                            var isWater = WorldGenInfo.LandShapeWaterMaps[mapIndex];

                            if (shape.Water[j, k] != isWater)
                            {
                                Debug.Log(shape.Water[j, k] + " != " + isWater);
                            }
                            // Debug.Assert(shape.Water[j, k] == isWater, shape.Water[j, k] + " != " + isWater);
                        }
                    }
                }

                // Debug.Log("Correct correctNoiseCount: " + correctNoiseCount);

                for (int i = 0; i < TerrainGraph.Count; i++)
                {
                    var node = TerrainGraph.Get(i);
                    var xNode = WorldGenInfo.TerrainNodes[i];

                    var worldPos = node.WorldPosition;
                    var xworldPos = xNode.WorldPosition;

                    if (worldPos != xworldPos)
                    {
                        Debug.Log(worldPos != xworldPos);
                    }
                    else
                    {
                        correctCount += (int)node.Type == (int)xNode.Type ? 1 : 0;

                        if ((int)node.Type != (int)xNode.Type)
                        {
                            Debug.Log(node.Type + " != " + xNode.Type);
                        }
                    }

                    // Debug.Assert(node.Type == xNode.Type, node.Type + " != " + xNode.Type);
                }
            }

            // Debug.Log("Correct count: " + correctCount);

            return true;
        }
    }
}