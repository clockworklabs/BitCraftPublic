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
        public bool ComputeNoiseBasedLakes(bool externalTest = false)
        {
            if (!SetElevation(true)) return false;

            InitializeTest("Compute Noise Based Lakes");

            if (Generate_Managed)
            {
                //MANAGED
                StartTest_Managed();

                WorldGraph.ComputeNoiseBasedLakes(WorldDefinition, TerrainGraph);

                EndTest_Managed();
            }

            //DOTS
            StartTest_DOTS();

            //note: Compute Depth translation is located in Set Elevation
            new X_SetElevationJobs.FloodFillMinJob()
            {
                TerrainNodes = WorldGenInfo.TerrainNodes,
                FilteredNodes = WorldGenInfo.LakeDepthNodes,
                TerrainWidth = WorldGenInfo.TerrainWidth,
                TerrainDepth = WorldGenInfo.TerrainDepth,
                NodeParameterCode = X_NodeParameterCode.Elevation,
            }.Schedule().Complete();

            new X_SetElevationJobs.ApplyDepthAndSetWaterLevelJob()
            {
                TerrainNodes = WorldGenInfo.TerrainNodes,
                Biomes = WorldGenInfo.Biomes,
                BiomesMultipliers = WorldGenInfo.BiomesMultipliers,
                BiomeCount = WorldGenInfo.BiomesCount,
                TerrainWidth = WorldGenInfo.TerrainWidth,
                TerrainDepth = WorldGenInfo.TerrainDepth,
            }.Schedule(/*WorldGenInfo.TerrainNodesLength, ParallelForBatchSize*/).Complete();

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
                        Debug.Log(i + " [ELE] (" + (node.Water + " | " + isSea) + ") " + node.Elevation + " != " + xNode.Elevation);
                    }

                    //check water level
                    var waterLevel = node.WaterLevel == xNode.WaterLevel;
                    if (!waterLevel)
                    {
                        Debug.Log(i + " [WLVL] (" + (xNode.Type == X_NodeType.Sea) + ") " + node.WaterLevel + " != " + xNode.WaterLevel);
                    }

                    //check lake depth
                    var lakeDepth = node.LakeDepth == xNode.LakeDepth;
                    if (!lakeDepth)
                    {
                        Debug.Log(i + " [LKD] " + node.LakeDepth + " != " + xNode.LakeDepth);
                    }

                    // if (!elevation ||
                    //     !waterLevel ||
                    //     !lakeDepth)
                    // {
                    //     break;
                    // }
                }
            }
            return true;
        }
    }
}