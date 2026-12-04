using BitCraft._Project.Tools.WorldGenDOTS.Data.Noise;
using BitCraft._Project.Tools.WorldGenDOTS.Enumerations;
using BitCraft._Project.Tools.WorldGenDOTS.Jobs;
using BitCraft.WorldGeneration_4_0;
using Unity.Jobs;
using UnityEngine;

namespace BitCraft._Project.Tools.WorldGenDOTS.Tests
{
    public partial class X_WorldGenTests
    {
        /// <summary>
        /// 
        /// </summary>
        /// <param name="externalTest"></param>
        /// <returns></returns>
        public bool SetElevation(bool externalTest = false)
        {
            if (!ComputeTerrainDistances(true)) return false;

            InitializeTest("Set Elevation");

            //MANAGED
            if (Generate_Managed)
            {
                StartTest_Managed();

                WorldGraph.SetElevation(WorldDefinition, TerrainGraph);

                EndTest_Managed();
            }

            //DOTS

            StartTest_DOTS();

            //calculate land elevation
            new X_SetElevationJobs.CalculateLandElevationJob()
            {
                TerrainNodes = WorldGenInfo.TerrainNodes,
                Biomes = WorldGenInfo.Biomes,
                LandShapeWaterMaps = WorldGenInfo.LandShapeWaterMaps,
                LandShapeNoiseMaps = WorldGenInfo.LandShapeNoiseMaps,
                Mountains = WorldGenInfo.Mountains,
                LandShapeDefinitions = WorldGenInfo.LandShapeDefinitions,
                TerrainNodeBiomeMultipliers = WorldGenInfo.BiomesMultipliers,
                BiomeNoiseBasedElevationLayers = WorldGenInfo.BiomeNoiseBasedElevationLayers,
                NoiseHelperSimplexNoise = X_Noise.NoiseHelperSimplexNoise,
                Lookup2D = X_Noise.Lookup2D,
                All = X_Noise.All,
                OctaveOffsets = X_Noise.NoiseHelperOctaveOffsets,
                LandCurve = WorldGenInfo.LandCurve,
                NoiseInfluence = WorldGenInfo.WorldDefinition.NoiseInfluence,
                Step = WorldDefinitionStep,
                LandShapeAreaSum = WorldGenInfo.LandShapeAreaSum,
                BiomeCount = WorldGenInfo.BiomesCount,
                MountainsCount = WorldGenInfo.MountainsCount,
                SeaLevel = WorldGenInfo.WorldDefinition.SeaLevel,
            }.Schedule(WorldGenInfo.TerrainNodesLength, ParallelForBatchSize).Complete();

            //calculate water level
            new X_SetElevationJobs.CalculateWaterLevelJob()
            {
                TerrainNodes = WorldGenInfo.TerrainNodes,
                TerrainWidth = WorldGenInfo.TerrainWidth,
                TerrainDepth = WorldGenInfo.TerrainDepth,
                SeaLevel = WorldGenInfo.WorldDefinition.SeaLevel,
                LakeNodes = WorldGenInfo.LakeNodes.AsParallelWriter(),
            }.Schedule(WorldGenInfo.TerrainNodesLength, ParallelForBatchSize).Complete();

            new X_SetElevationJobs.FloodFillMinJob()
            {
                TerrainNodes = WorldGenInfo.TerrainNodes,
                FilteredNodes = WorldGenInfo.LakeNodes,
                TerrainWidth = WorldGenInfo.TerrainWidth,
                TerrainDepth = WorldGenInfo.TerrainDepth,
                NodeParameterCode = X_NodeParameterCode.WaterLevel,
            }.Schedule().Complete();

            //extend water level
            new X_SetElevationJobs.ExtendWaterLevelJob()
            {
                TerrainNodes = WorldGenInfo.TerrainNodes,
                TerrainWidth = WorldGenInfo.TerrainWidth,
                TerrainDepth = WorldGenInfo.TerrainDepth,
            }.Schedule(WorldGenInfo.TerrainNodesLength, ParallelForBatchSize).Complete();

            //calculate water elevation
            new X_SetElevationJobs.CalculateWaterElevationOrLakeDepthJob()
            {
                TerrainNodes = WorldGenInfo.TerrainNodes,
                LandShapeDefinitions = WorldGenInfo.LandShapeDefinitions,
                LandShapeNoiseMaps = WorldGenInfo.LandShapeNoiseMaps,
                LandShapeWaterMaps = WorldGenInfo.LandShapeWaterMaps,
                Biomes = WorldGenInfo.Biomes,
                SeaLevel = WorldGenInfo.WorldDefinition.SeaLevel,
                LandShapeAreaSum = WorldGenInfo.LandShapeAreaSum,
                BiomeCount = WorldGenInfo.BiomesCount,
                Step = WorldDefinitionStep,
                BiomeMultipliers = WorldGenInfo.BiomesMultipliers,
                Lookup2D = X_Noise.Lookup2D,
                All = X_Noise.All,
                OctaveOffsets = X_Noise.NoiseHelperOctaveOffsets,
                SimplexNoise_NH = X_Noise.NoiseHelperSimplexNoise,
                LakeDepthNodes = WorldGenInfo.LakeDepthNodes.AsParallelWriter(),
            }.Schedule(WorldGenInfo.TerrainNodesLength, ParallelForBatchSize).Complete();

            EndTest_DOTS();

            if (!externalTest)
            {
                CompleteTest();
            }

            if (!externalTest && VerifyData)
            {
                //check water level and elevation
                //verify data
                for (int i = 0; i < TerrainGraph.Count; i++)
                {
                    var node = TerrainGraph.Get(i);
                    var xNode = WorldGenInfo.TerrainNodes[i];

                    //check elevation
                    var elevation = node.Elevation == xNode.Elevation;
                    if (!elevation)
                    {
                        var isSea = (xNode.Type == X_NodeType.Sea);
                        Debug.Log(i + " [ELE] (" + (node.Water + " | " + isSea) + " b: " + node.Biomes + ") " + node.Elevation + " != " + xNode.Elevation);
                    }

                    //check water level
                    var waterLevel = node.WaterLevel == xNode.WaterLevel;
                    if (!waterLevel)
                    {
                        Debug.Log(i + " [WLVL] (" + (xNode.Type == X_NodeType.Sea) + ") " + node.WaterLevel + " != " + xNode.WaterLevel);
                    }

                    // if (!elevation ||
                    //     !waterLevel)
                    // {
                    //     break;
                    // }
                }
            }
            return true;
        }
    }
}