using BitCraft._Project.Tools.WorldGenDOTS.Data.Nodes;
using BitCraft._Project.Tools.WorldGenDOTS.Utilities;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;

namespace BitCraft._Project.Tools.WorldGenDOTS.Jobs
{
    public class X_EntityGraphJobs
    {
        [BurstCompile]
        public struct InitializeEntityNodesJob : IJobParallelFor
        {
            [NativeDisableParallelForRestriction] public NativeArray<X_TerrainNode> TerrainNodes;
            [NativeDisableParallelForRestriction] public NativeArray<X_EntityNode> EntityNodes;

            public int EntityWidth;
            public int TerrainWidth;
            public int TerrainDepth;
            public int EntityCount;

            [NativeDisableParallelForRestriction] public NativeArray<bool> TakenGrid_Buildings;

            public void Execute()
            {
                for (int i = 0; i < EntityCount; i++)
                {
                    Execute(i);
                }
            }

            public void Execute(int index)
            {
                var node = EntityNodes[index];

                //get coordinates
                var coord2D = X_MathUtils.ConvertTo2D(index, EntityWidth);
                var coords = HexCoordinates.FromOffsetCoordinates(coord2D.x, coord2D.y, Dimensions.OVERWORLD);
                node.Coordinates = coords;

                //find terrain node coordinates
                var terrainCoordinates = coords.TerrainCoordinates();

                //set terrain node ids
                var terrainNodeId1 = X_HexCoordinates.GetIndex(terrainCoordinates.Item1, TerrainWidth, TerrainDepth);
                var terrainNodeId2 = X_HexCoordinates.GetIndex(terrainCoordinates.Item2, TerrainWidth, TerrainDepth);
                var terrainNodeId3 = X_HexCoordinates.GetIndex(terrainCoordinates.Item3, TerrainWidth, TerrainDepth);
                node.SetTerrainNodeIds(terrainNodeId1, terrainNodeId2, terrainNodeId3);

                //init data ids
                node.SetBuildingDataId(-1);
                node.SetResourceDataId(-1);

                //update node
                EntityNodes[index] = node;

                //init taken grid
                TakenGrid_Buildings[index] = node.IsUnevenTerrain(TerrainNodes, 0) || node.AnyUnderwater(TerrainNodes);
            }
        }
    }
}