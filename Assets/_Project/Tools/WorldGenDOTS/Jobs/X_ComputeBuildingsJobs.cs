using System.Collections.Generic;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions.Building;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Nodes;
using BitCraft._Project.Tools.WorldGenDOTS.Utilities;
using BitCraft.Spacetime;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using Random = Unity.Mathematics.Random;

namespace BitCraft._Project.Tools.WorldGenDOTS.Jobs
{
    public class X_ComputeBuildingsJobs
    {
        [BurstCompile]
        public struct FindBiomeBuildingsToGenerateJob : IJobParallelFor
        {
            [ReadOnly] public NativeParallelHashMap<int2, int> IndexedBuildingBiomes;
            [ReadOnly] public NativeList<X_BuildingBiome> BuildingBiomes;
            [WriteOnly] public NativeParallelHashMap<int2, byte>.ParallelWriter IndexedBuildingsToGen;
            [WriteOnly] public NativeParallelHashMap<int, X_BuildingGen>.ParallelWriter BuildingGens;

            public int BuildingsCount;
            public int BiomeIndex;
            public int DebugIndexEnd;

            public void Execute(int index)
            {
                var indexEnd = DebugIndexEnd < 0 ? BuildingsCount : math.min(BuildingsCount, DebugIndexEnd + 1);

                //get buildings to generate in biome
                for (int buildingIndex = 0; buildingIndex < indexEnd; buildingIndex++)
                {
                    if (IndexedBuildingBiomes.TryGetValue(new int2(buildingIndex, BiomeIndex),
                            out var buildingBiomeIndex))
                    {
                        //add building gen
                        IndexedBuildingsToGen.TryAdd(new int2(buildingBiomeIndex, buildingIndex), 0);
                        var buildingBiome = BuildingBiomes[buildingBiomeIndex];
                        BuildingGens.TryAdd(buildingBiomeIndex, new X_BuildingGen(buildingBiomeIndex, buildingBiome));
                        // Debug.Log("[DOTS] adding building " + buildingIndex + " with building biome " + buildingBiomeIndex);
                    }
                }
            }
        }

        /// <summary>
        /// 
        /// </summary>
        [BurstCompile]
        public struct CopyBuildingsToGenToListJob : IJob
        {
            public NativeParallelHashMap<int2, byte> IndexedBuildingsToGen;
            public NativeList<int> BuildingsToGenList;

            public bool UseOptimizations;

            public void Execute()
            {
                var array = IndexedBuildingsToGen.GetKeyArray(Allocator.Temp);

                if (!UseOptimizations)
                {
                    array.Sort(new X_SortInt2YAscending());
                }

                for (int i = 0; i < array.Length; i++)
                {
                    BuildingsToGenList.Add(array[i].x);
                }

                array.Dispose();
            }
        }

        /// <summary>
        /// 
        /// </summary>
        [BurstCompile]
        public struct FindValidOriginsJob : IJob
        {
            [ReadOnly] public NativeArray<bool> TakenGrid;
            [ReadOnly] public NativeArray<X_EntityNode> EntityNodes;
            [ReadOnly] public NativeArray<float> BiomeMultipliers;

            [NativeDisableParallelForRestriction] public NativeArray<bool> ValidGrid;
            [WriteOnly] public NativeList<int> ValidOrigins;

            public int BiomeIndex;
            public int BiomeCount;
            public int EntityCount;

            public void Execute()
            {
                for (int ei = 0; ei < EntityCount; ei++)
                {
                    //ignore if taken
                    if (TakenGrid[ei]) continue;

                    var node = EntityNodes[ei];

                    var biomeValue = node.GetBiomeValue(BiomeIndex, BiomeMultipliers, BiomeCount);

                    //ignore if less equal to 0
                    if (biomeValue <= 0) continue;

                    ValidGrid[ei] = true;
                    ValidOrigins.Add(ei);
                }
            }
        }

        [BurstCompile]
        public struct PlaceBuildingsJob : IJob
        {
            [ReadOnly] public NativeArray<X_BuildingDefinition> BuildingDefinitions;
            [ReadOnly] public NativeArray<float> BiomeMultipliers;
            [ReadOnly] public NativeArray<X_BuildingBiome> BuildingBiomes;
            [ReadOnly] public NativeArray<X_TerrainNode> TerrainNodes;
            [ReadOnly] public NativeArray<HexCoordinates> BuildingFootprints;
            [ReadOnly] public NativeArray<int> IgnoredBuildings;

            [NativeDisableParallelForRestriction] public NativeArray<bool> TakenGrid;
            [NativeDisableParallelForRestriction] public NativeParallelHashMap<int, X_BuildingData> BuildingDatas;
            [NativeDisableParallelForRestriction] public NativeArray<X_EntityNode> EntityNodes;

            public int EntityWidth;
            public int EntityDepth;

            [ReadOnly] public NativeArray<HexDirection> HexDirectionsFlat;
            public int HexDirectionsFlatLength;

            public NativeList<HexCoordinates> BuildingCoords;
            public NativeParallelHashMap<int, X_BuildingGen> BuildingGens;
            public NativeList<int> ValidOrigins;
            public NativeArray<bool> ValidGrid;
            public NativeList<int> BuildingsToGen;

            public bool UseOptimizations;
            public Random RNG;
            public int BiomeCount;
            public int DebugIndexEnd;

            public void Execute()
            {
                var validOriginsLength = ValidOrigins.Length;
                var buildingsToGenCount = BuildingsToGen.Length;
                while (validOriginsLength > 0 &&
                       buildingsToGenCount > 0)
                {
                    //get random index
                    var randomValidOriginIndex = RNG.NextInt(0, validOriginsLength);
                    var entityNodeIndex = ValidOrigins[randomValidOriginIndex];
                    var entityNode = EntityNodes[entityNodeIndex];

                    for (int i = buildingsToGenCount - 1; i >= 0; i--)
                    {
                        //randomly ignore to prevent potential exclusive use if biome value is not <1
                        var randomlyChosen = RNG.NextBool();
                        if (!randomlyChosen) continue;

                        var buildingBiomeIndex = BuildingsToGen[i];
                        var buildingBiome = BuildingBiomes[buildingBiomeIndex];
                        var buildingGen = BuildingGens[buildingBiomeIndex];
                        var biomeValue = entityNode.GetBiomeValue(buildingBiome.BiomeIndex, BiomeMultipliers, BiomeCount);

                        //biome multiplier chance
                        if (biomeValue < 1)
                        {
                            var rand = buildingGen.Random;
                            var randomlyChosenBiomeChance = rand.NextBoolChance(biomeValue);
                            buildingGen.SetRandom(rand);
                            BuildingGens[buildingBiomeIndex] = buildingGen;
                            if (!randomlyChosenBiomeChance) continue;
                        }

                        if (buildingBiome.Max != 0 &&
                            buildingGen.PlacementCount > buildingBiome.Max)
                        {
                            //finished placing or could not place
                            BuildingsToGen.RemoveAtSwapBack(i);
                            buildingsToGenCount--;
                        }
                        //generated, don't need to look further
                        else if (GenerateNext(buildingBiomeIndex, buildingBiome, randomValidOriginIndex))
                        {
                            break;
                        }
                    }

                    ValidOrigins.RemoveAtSwapBack(randomValidOriginIndex);
                    validOriginsLength--;
                }
            }

            /// <summary>
            /// 
            /// </summary>
            /// <param name="buildingBiomeIndex"></param>
            /// <param name="buildingBiome"></param>
            /// <param name="validOriginIndex"></param>
            /// <returns></returns>
            private bool GenerateNext(int buildingBiomeIndex, X_BuildingBiome buildingBiome, int validOriginIndex)
            {
                var attempts = buildingBiome.PoissonDiscSampling.Attempts;

                while (attempts > 0)
                {
                    //get the node id
                    var centerEntityIndex = ValidOrigins[validOriginIndex];

                    //if occupy, return true
                    if (Occupy(buildingBiomeIndex, centerEntityIndex))
                    {
                        var buildingGen = BuildingGens[buildingBiomeIndex];
                        buildingGen.IncrementPlacementCount();
                        BuildingGens[buildingBiomeIndex] = buildingGen;
                        return true;
                    }

                    attempts--;
                }

                return false;
            }

            /// <summary>
            /// 
            /// </summary>
            /// <param name="buildingBiomeIndex"></param>
            /// <param name="centerEntityIndex"></param>
            /// <returns></returns>
            private bool Occupy(int buildingBiomeIndex, int centerEntityIndex)
            {
                //make sure position is still valid
                if (!ValidGrid[centerEntityIndex])
                {
                    return false;
                }

                var buildingGen = BuildingGens[buildingBiomeIndex];
                var entityNode = EntityNodes[centerEntityIndex];
                var nodeCoords = entityNode.Coordinates;
                var buildingBiome = BuildingBiomes[buildingBiomeIndex];

                //make sure all building positions are away from existing
                for (int i = 0; i < BuildingCoords.Length; i++)
                {
                    var buildingCoord = BuildingCoords[i];
                    if (nodeCoords.DistanceTo(buildingCoord) <= buildingBiome.PoissonDiscSampling.MinDistance)
                    {
                        return false;
                    }
                }

                var rand = buildingGen.Random;
                var randI = rand.NextInt(HexDirectionsFlatLength);
                buildingGen.SetRandom(rand);
                BuildingGens[buildingBiomeIndex] = buildingGen;

                var facingDirection = HexDirectionsFlat[randI];

                var valid = false;
                var buildingDef = BuildingDefinitions[buildingBiome.BuildingIndex];

                //get facing direction
                for (int i = 0; i < HexDirectionsFlatLength; i++)
                {
                    if (IsValid(buildingBiomeIndex, buildingDef, centerEntityIndex, facingDirection))
                    {
                        valid = true;
                        break;
                    }

                    facingDirection = facingDirection.NextFlat();
                }

                //not valid
                if (!valid)
                {
                    return false;
                }

                //add coords to buildings
                BuildingCoords.Add(nodeCoords);

                //check if ignored
                var ignored = X_BuildingsMapUtilities.IsIgnored(centerEntityIndex, buildingBiome.BuildingIndex,
                    IgnoredBuildings);
                if (!ignored || DebugIndexEnd == buildingBiome.BuildingIndex)
                {
                    var footprintStartIndex = buildingDef.BuildingDetails.FootprintStartIndex;
                    var footprintCount = buildingDef.BuildingDetails.FootprintCount;

                    //apply footprint
                    for (int i = 0; i < footprintCount; i++)
                    {
                        var delta = BuildingFootprints[footprintStartIndex + i];

                        var takenCoordinates = new HexCoordinates(nodeCoords.X + delta.X, nodeCoords.Z + delta.Z,
                            Dimensions.OVERWORLD).RotateAround(nodeCoords, (int)facingDirection / 2);
                        var takenEntityNodeIndex =
                            X_HexCoordinates.GetIndex(takenCoordinates, EntityWidth, EntityDepth);

                        //remove footprints from valid grid
                        ValidGrid[takenEntityNodeIndex] = false;

                        //update taken grid
                        TakenGrid[takenEntityNodeIndex] = true;

                        var takenNode = EntityNodes[takenEntityNodeIndex];
                        var isCenter = takenEntityNodeIndex == centerEntityIndex;

                        //add/update building data
                        var buildingData = new X_BuildingData(isCenter ? buildingDef.Id : -1, facingDirection, ignored,
                            buildingBiomeIndex);

                        var buildingDataId = takenEntityNodeIndex;

                        //set building data
                        if (!BuildingDatas.TryAdd(buildingDataId, buildingData))
                        {
                            BuildingDatas[buildingDataId] = buildingData;
                        }

                        //update building data id (note: use entity index)
                        takenNode.SetBuildingDataId(buildingDataId);
                        EntityNodes[takenEntityNodeIndex] = takenNode;
                    }
                }

                //update valid grid at center index
                ValidGrid[(centerEntityIndex)] = false;

                const HexDirection outDirection = HexDirection.Ne; // direction to move out for every ring

                //take positions in min distance
                for (int i = 1; i < buildingBiome.PoissonDiscSampling.MinDistance; i++)
                {
                    nodeCoords = nodeCoords.Neighbor(outDirection);
                    var direction = outDirection.NextFlat().NextFlat();
                    for (var j = 0; j != 6; ++j)
                    {
                        for (var k = 0; k != i; ++k)
                        {
                            nodeCoords = nodeCoords.Neighbor(direction);
                            var neighborIndex = X_HexCoordinates.GetIndex(nodeCoords, EntityWidth, EntityDepth);
                            if (neighborIndex >= 0)
                            {
                                ValidGrid[(neighborIndex)] = false;
                                TakenGrid[neighborIndex] = true;
                            }
                        }

                        direction = direction.NextFlat();
                    }
                }

                return true;
            }

            /// <summary>
            /// 
            /// </summary>
            /// <param name="buildingBiomeIndex"></param>
            /// <param name="buildingDef"></param>
            /// <param name="centerIndex"></param>
            /// <param name="direction"></param>
            /// <returns></returns>
            bool IsValid(int buildingBiomeIndex, X_BuildingDefinition buildingDef, int centerIndex,
                HexDirection direction)
            {
                //make sure exists and valid
                if (centerIndex < 0 ||
                    !ValidGrid[(centerIndex)])
                {
                    return false;
                }

                var centerNode = EntityNodes[centerIndex];
                var center = centerNode.Coordinates;

                //ignore if uneven terrain
                if (centerNode.IsUnevenTerrain(TerrainNodes, 0))
                {
                    return false;
                }

                //ignore if negative elevation
                var elevation = centerNode.GetElevation(TerrainNodes);
                if (elevation < 0)
                {
                    return false;
                }

                var footprintStartIndex = buildingDef.BuildingDetails.FootprintStartIndex;
                var footprintCount = buildingDef.BuildingDetails.FootprintCount;

                for (int i = 0; i < footprintCount; i++)
                {
                    var delta = BuildingFootprints[footprintStartIndex + i];

                    //ignore center
                    if (delta.X == 0 &&
                        delta.Z == 0)
                    {
                        continue;
                    }

                    var footprintCoords =
                        new HexCoordinates(center.X + delta.X, center.Z + delta.Z, Dimensions.OVERWORLD).RotateAround(
                            center, (int)direction / 2);
                    var footprintNodeIndex = X_HexCoordinates.GetIndex(footprintCoords, EntityWidth, EntityDepth);

                    //check valid
                    if (footprintNodeIndex < 0 ||
                        !ValidGrid[(footprintNodeIndex)])
                    {
                        return false;
                    }

                    //check uneven and different elevation
                    var node = EntityNodes[footprintNodeIndex];
                    if (node.IsUnevenTerrain(TerrainNodes, 0) ||
                        node.GetElevation(TerrainNodes) != elevation)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        [BurstCompile]
        public struct GetBuildingDatasAsList : IJob
        {
            [ReadOnly] public NativeParallelHashMap<int, X_BuildingData> BuildingDatas;
            [WriteOnly] public NativeList<int> BuildingDatasList;

            public void Execute()
            {
                var arr = BuildingDatas.GetKeyArray(Allocator.Temp);
                for (int i = 0; i < arr.Length; i++)
                {
                    BuildingDatasList.Add(arr[i]);
                }

                arr.Dispose();
            }
        }

        /// <summary>
        /// 
        /// </summary>
        [BurstCompile]
        public struct FindInvalidBuildingsJob : IJobParallelForDefer
        {
            [NativeDisableParallelForRestriction] public NativeArray<X_EntityNode> EntityNodes;
            [ReadOnly] public NativeList<X_BuildingBiome> BuildingBiomes;

            [ReadOnly, NativeDisableParallelForRestriction]
            public NativeList<int> BuildingDatasKeysList;

            [WriteOnly] public NativeParallelHashMap<int, byte>.ParallelWriter BuildingsToRemove;
            [ReadOnly] public NativeParallelHashMap<int, X_BuildingData> BuildingDatas;

            public void Execute()
            {
                //compare each building min distance
                //if either one is too close to the other, remove the smaller distance

                for (int i = 0; i < BuildingDatasKeysList.Length; i++)
                {
                    Execute(i);
                }
            }

            public void Execute(int i)
            {
                var entityNodeIndex_i = BuildingDatasKeysList[i];
                var entityNode_i = EntityNodes[entityNodeIndex_i];

                //buildings are created but only the center is associated with the building data.
                //since we are checking distance from center, all other buildings are unnecessary
                if (entityNode_i.BuildingDataId < 0) return;

                var data_i = BuildingDatas[entityNodeIndex_i];
                var buildingBiome_i = BuildingBiomes[data_i.BuildingBiomeId];
                var minDist_i = buildingBiome_i.PoissonDiscSampling.MinDistance;

                for (int j = 0; j < BuildingDatasKeysList.Length; j++)
                {
                    var entityNodeIndex_j = BuildingDatasKeysList[j];

                    //ignore equal
                    if (entityNodeIndex_j == entityNodeIndex_i) continue;

                    var entityNode_j = EntityNodes[entityNodeIndex_j];

                    //ignore entity nodes that are not center
                    if (entityNode_j.BuildingDataId < 0) continue;

                    var data_j = BuildingDatas[entityNodeIndex_j];
                    var buildingBiome_j = BuildingBiomes[data_j.BuildingBiomeId];
                    var minDist_j = buildingBiome_j.PoissonDiscSampling.MinDistance;

                    var dist = entityNode_i.Coordinates.DistanceTo(entityNode_j.Coordinates);

                    //will check j when j is i
                    if (dist < minDist_i &&
                        minDist_i >= minDist_j)
                    {
                        BuildingsToRemove.TryAdd(j, 0);
                    }
                }
            }
        }

        /// <summary>
        /// 
        /// </summary>
        [BurstCompile]
        public struct RemoveInvalidBuildingsJob : IJob
        {
            [NativeDisableParallelForRestriction] public NativeArray<X_EntityNode> EntityNodes;
            [ReadOnly] public NativeParallelHashMap<int, byte> BuildingDatasToRemove;
            [NativeDisableParallelForRestriction] public NativeParallelHashMap<int, X_BuildingData> BuildingDatas;

            public void Execute()
            {
                var toRemove = BuildingDatasToRemove.GetKeyArray(Allocator.Temp);

                for (int i = 0; i < toRemove.Length; i++)
                {
                    //note: building data id and entity node id are the same

                    //remove building from entity
                    var entityNodeId = toRemove[i];
                    var entityNode = EntityNodes[entityNodeId];
                    entityNode.SetBuildingDataId(-1);
                    EntityNodes[entityNodeId] = entityNode;

                    //remove building
                    BuildingDatas.Remove(entityNodeId);
                }

                toRemove.Dispose();
            }
        }

        public struct X_SortInt2YAscending : IComparer<int2>
        {
            public int Compare(int2 x, int2 y)
            {
                if (x.y < y.y) return -1;
                return x.y > y.y ? 1 : 0;
            }
        }
    }
}