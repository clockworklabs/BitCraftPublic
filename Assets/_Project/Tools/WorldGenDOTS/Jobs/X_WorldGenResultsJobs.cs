using BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions.Building;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions.Resource;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Nodes;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace BitCraft._Project.Tools.WorldGenDOTS.Jobs
{
    public class X_WorldGenResultsJobs
    {
        [BurstCompile]
        public struct FetchEntityResults : IJob
        {
            public NativeParallelHashMap<int, int> ResourceCounts;
            public NativeParallelHashMap<int, int> BuildingCounts;
            [ReadOnly] public NativeArray<X_EntityNode> EntityNodes;
            [ReadOnly] public NativeParallelHashMap<int, X_ResourceData> ResourceDatas;
            [ReadOnly] public NativeParallelHashMap<int, X_BuildingData> BuildingDatas;

            public void Execute()
            {
                for (int i = 0; i < EntityNodes.Length; i++)
                {
                    var entityNode = EntityNodes[i];

                    //resources
                    if (entityNode.HasResource && 
                        ResourceDatas.TryGetValue(entityNode.ResourceDataId, out var resourceData) &&
                        resourceData.ResourceId >= 0)
                    {
                        if (!ResourceCounts.TryGetValue(resourceData.ResourceIndex, out var resourceCount))
                        {
                            ResourceCounts.Add(resourceData.ResourceIndex, 1);
                        }
                        else
                        {
                            resourceCount++;
                            ResourceCounts[resourceData.ResourceIndex] = resourceCount;
                        }
                    }

                    //buildings
                    if (entityNode.HasBuilding &&
                        BuildingDatas.TryGetValue(entityNode.BuildingDataId, out var buildingData) &&
                        buildingData.BuildingDefId >= 0)
                    {
                        if (!BuildingCounts.TryGetValue(buildingData.BuildingDefId, out var buildingCount))
                        {
                            BuildingCounts.Add(buildingData.BuildingDefId, 1);
                        }
                        else
                        {
                            buildingCount++;
                            BuildingCounts[buildingData.BuildingDefId] = buildingCount;
                        }
                    }
                }
            }
        }
    }
}