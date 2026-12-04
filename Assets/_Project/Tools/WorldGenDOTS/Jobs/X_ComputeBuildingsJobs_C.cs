using BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions.Building;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Nodes;
using BitCraft._Project.Tools.WorldGenDOTS.Utilities;
using BitCraft.Spacetime;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace BitCraft._Project.Tools.WorldGenDOTS.Jobs
{
    public class X_ComputeBuildingsJobs_C
    {

        [BurstCompile]
        public struct SetCapacityOfOriginsGridJob : IJob
        {
            public NativeList<int> BuildingsToGenList;
            public NativeParallelHashMap<int, int> ValidOrigins;
            public NativeParallelHashMap<int, bool> ValidGrid;

            public int EntityCount;

            public int MaxCap;

            public void Execute()
            {
                var genCount = BuildingsToGenList.Length;
                var cap = EntityCount;

                if (genCount > 1)
                {
                    cap = math.min(EntityCount * genCount, MaxCap);
                }

                if (cap > ValidOrigins.Capacity)
                {
                    ValidOrigins.Capacity = cap;
                }

                if (cap > ValidGrid.Capacity)
                {
                    ValidGrid.Capacity = cap;
                }
            }
        }

        [BurstCompile]
        public struct FindValidOriginsJob : IJobParallelFor
        {
            [ReadOnly] public NativeArray<int> BuildingsToGen;
            [ReadOnly] public NativeArray<bool> TakenGrid;
            [ReadOnly] public NativeArray<X_EntityNode> EntityNodes;
            [ReadOnly] public NativeArray<float> BiomeMultipliers;
            [ReadOnly] public NativeList<X_BuildingBiome> BuildingBiomes;
            [ReadOnly] public NativeList<HexCoordinates> BuildingCoords;

            [WriteOnly] public NativeParallelHashMap<int, bool>.ParallelWriter ValidGrid;
            [WriteOnly] public NativeParallelHashMap<int, int>.ParallelWriter ValidOrigins;
            [NativeDisableParallelForRestriction] public NativeParallelHashMap<int, X_BuildingGen> BuildingGens;

            public int BiomeIndex;
            public int BiomeCount;

            public int EntityCount;
            private int _validOriginSum;

            public void Execute()
            {
                _validOriginSum = 0;
                for (int i = 0; i < BuildingsToGen.Length; i++)
                {
                    Execute(i);
                }
            }

            public void Execute(int i)
            {
                // var validOriginsStartTime = DateTime.UtcNow;
                var buildingBiomeIndex = BuildingsToGen[i];

                var buildingBiome = BuildingBiomes[buildingBiomeIndex];
                var buildingGen = BuildingGens[buildingBiomeIndex];

                var validOriginCountInner = 0;
                var validGridStartIndex = buildingBiomeIndex * EntityCount;
                for (int ei = 0; ei < EntityCount; ei++)
                {
                    //ignore if taken
                    if (TakenGrid[ei]) continue;

                    var node = EntityNodes[ei];

                    var biomeValue = node.GetBiomeValue(BiomeIndex, BiomeMultipliers, BiomeCount);

                    //ignore if less equal to 0
                    if (biomeValue <= 0) continue;

                    var id = validGridStartIndex + ei;
                    ValidGrid.TryAdd(id, true);

                    //less than one, randomly choose
                    if (biomeValue < 1)
                    {
                        var rand = buildingGen.Random;
                        var randomlyChosen = rand.NextBoolChance(biomeValue);
                        buildingGen.SetRandom(rand);

                        if (!randomlyChosen) continue;
                    }

                    //make sure valid origins are not in range of existing 
                    var validOrigin = true;
                    for (int j = 0; j < BuildingCoords.Length; j++)
                    {
                        if (node.Coordinates.DistanceTo(BuildingCoords[j]) <=
                            buildingBiome.PoissonDiscSampling.MinDistance)
                        {
                            validOrigin = false;
                            break;
                        }
                    }

                    //add entity node index origin if valid
                    if (validOrigin)
                    {
                        ValidOrigins.TryAdd(_validOriginSum + validOriginCountInner, ei);
                        validOriginCountInner++;
                    }
                }

                //update building gen start index and counts
                buildingGen.SetValidOriginCountCurrent(validOriginCountInner);
                buildingGen.SetValidOriginCount(validOriginCountInner);
                buildingGen.SetValidOriginStartIndex(_validOriginSum);
                BuildingGens[buildingBiomeIndex] = buildingGen;

                _validOriginSum += validOriginCountInner;
                // Debug.Log("Duration Valid Origins: " + (DateTime.UtcNow.Subtract(validOriginsStartTime).TotalSeconds));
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
            public int EntityCount;

            [ReadOnly] public NativeArray<HexDirection> HexDirectionsFlat;

            public NativeList<HexCoordinates> BuildingCoords;
            public NativeParallelHashMap<int, X_BuildingGen> BuildingGens;
            public NativeParallelHashMap<int, int> ValidOrigins;
            public NativeParallelHashMap<int, bool> ValidGrid;
            public NativeList<int> BuildingsToGen;

            public void Execute()
            {
                var count = 0;

                while (BuildingsToGen.Length > 0)
                {
                    var buildingBiomeIndex = BuildingsToGen[0];
                    var buildingBiome = BuildingBiomes[buildingBiomeIndex];
                    var buildingGen = BuildingGens[buildingBiomeIndex];

                    //if complete finished generating building, don't add back on the queue
                    if ((buildingBiome.Max != 0 && buildingGen.PlacementCount > buildingBiome.Max) ||
                        !GenerateNext(buildingBiomeIndex, buildingBiome))
                    {
                        //finished placing or could not place
                        BuildingsToGen.RemoveAt(0);
                    }
                    else
                    {
                        BuildingsToGen.RemoveAt(0);
                        BuildingsToGen.Add(buildingBiomeIndex);
                    }

                    count++;
                    if (count > 10000)
                    {
                        // Debug.Log("Broke on count with " + buildingsToGen.Length + " left to generate . . .");
                        break;
                    }
                }
            }


            /// <summary>
            /// 
            /// </summary>
            /// <param name="buildingBiomeIndex"></param>
            /// <param name="buildingBiome"></param>
            /// <returns></returns>
            private bool GenerateNext(int buildingBiomeIndex, X_BuildingBiome buildingBiome)
            {
                var attempts = buildingBiome.PoissonDiscSampling.Attempts;

                while (attempts > 0 &&
                       BuildingGens[buildingBiomeIndex].ValidOriginCountCurrent > 0)
                {
                    //get valid origin id
                    if (!GetValidOrigin_MaintainOrder(buildingBiomeIndex, out var validOriginIndex))
                    {
                        attempts--;
                        continue;
                    }

                    //get the node id
                    var centerEntityIndex = ValidOrigins[validOriginIndex];
                    X_BuildingGen buildingGen;

                    //if occupy, return true
                    if (Occupy(buildingBiomeIndex, centerEntityIndex))
                    {
                        buildingGen = BuildingGens[buildingBiomeIndex];
                        buildingGen.IncrementPlacementCount();
                        BuildingGens[buildingBiomeIndex] = buildingGen;

                        // Debug.Log(
                        //     "Occupy " + BuildingDefinitions[buildingBiome.BuildingIndex].BuildingDetails.Id +
                        //     " at " + centerEntityIndex);
                        return true;
                    }

                    //"remove"
                    buildingGen = BuildingGens[buildingBiomeIndex];
                    buildingGen.DecrementValidOriginCountCurrent();
                    BuildingGens[buildingBiomeIndex] = buildingGen;

                    //remove origin
                    ValidOrigins.Remove(validOriginIndex);
                    attempts--;
                }

                return false;
            }

            /// <summary>
            /// 
            /// </summary>
            /// <param name="buildingBiomeIndex"></param>
            /// <param name="validOriginIndex"></param>
            /// <returns></returns>
            private bool GetValidOrigin_MaintainOrder(int buildingBiomeIndex, out int validOriginIndex)
            {
                var buildingGen = BuildingGens[buildingBiomeIndex];
                var rand = buildingGen.Random;
                var currentCountIndex = rand.NextInt(buildingGen.ValidOriginCountCurrent);
                buildingGen.SetRandom(rand);
                BuildingGens[buildingBiomeIndex] = buildingGen;

                var chosenLocalIndex = 0;
                var startIndex = buildingGen.ValidOriginStartIndex;

                //find first valid index
                while (!ValidOrigins.ContainsKey(startIndex + chosenLocalIndex) &&
                       chosenLocalIndex < buildingGen.ValidOriginCount)
                {
                    chosenLocalIndex++;
                }

                //use non-empty until local index attained
                if (currentCountIndex > 0)
                {
                    var validCount = 0;
                    chosenLocalIndex++;

                    while (chosenLocalIndex < buildingGen.ValidOriginCount)
                    {
                        //find next valid
                        while (!ValidOrigins.ContainsKey(startIndex + chosenLocalIndex) &&
                               chosenLocalIndex < buildingGen.ValidOriginCount)
                        {
                            chosenLocalIndex++;
                        }

                        //increment to get next node
                        validCount++;

                        if (validCount == currentCountIndex)
                        {
                            break;
                        }

                        chosenLocalIndex++;
                    }
                }

                validOriginIndex = startIndex + chosenLocalIndex;
                return ValidOrigins.ContainsKey(validOriginIndex);
            }

            /// <summary>
            /// 
            /// </summary>
            /// <param name="buildingBiomeIndex"></param>
            /// <param name="centerEntityIndex"></param>
            /// <returns></returns>
            private bool Occupy(int buildingBiomeIndex, int centerEntityIndex)
            {
                var buildingGen = BuildingGens[buildingBiomeIndex];

                var validGridId = buildingBiomeIndex * EntityCount + centerEntityIndex;

                //make sure position is still valid
                if (!ValidGrid.ContainsKey(validGridId))
                {
                    return false;
                }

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
                var randI = rand.NextInt(HexDirectionsFlat.Length);
                buildingGen.SetRandom(rand);
                BuildingGens[buildingBiomeIndex] = buildingGen;

                var facingDirection = HexDirectionsFlat[randI];

                var valid = false;
                var buildingDef = BuildingDefinitions[buildingBiome.BuildingIndex];

                //get facing direction
                for (int i = 0; i < HexDirectionsFlat.Length; i++)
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
                if (!ignored)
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
                        //update all taken indexes on valid grids
                        for (int j = 0; j < BuildingsToGen.Length; j++)
                        {
                            var biomeBuildingIndexj = BuildingsToGen[j];
                            ValidGrid.Remove(biomeBuildingIndexj * EntityCount + takenEntityNodeIndex);
                        }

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
                        EntityNodes[buildingDataId] = takenNode;
                    }
                }

                //update valid grid at center index
                ValidGrid.Remove(buildingBiomeIndex * EntityCount + centerEntityIndex);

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
                                ValidGrid.Remove(buildingBiomeIndex * EntityCount + neighborIndex);
                                TakenGrid[neighborIndex] = true;
                            }
                        }

                        direction = direction.NextFlat();
                    }
                }

                //remove from other valid origins that are close
                RemoveValidOriginsFromOtherBuildingGens(nodeCoords);

                return true;
            }

            /// <summary>
            /// 
            /// </summary>
            /// <param name="nodeCoords"></param>
            private void RemoveValidOriginsFromOtherBuildingGens(HexCoordinates nodeCoords)
            {
                //remove valid origins from each
                for (int i = 0; i < BuildingsToGen.Length; i++)
                {
                    var buildingBiomeIndex = BuildingsToGen[i];
                    var buildingGen = BuildingGens[buildingBiomeIndex];
                    var buildingBiome = BuildingBiomes[buildingBiomeIndex];

                    var validOriginCount = buildingGen.ValidOriginCount;
                    var startIndex = buildingGen.ValidOriginStartIndex;
                    for (int j = 0; j < validOriginCount; j++)
                    {
                        var validIndex = startIndex + j;

                        if (!ValidOrigins.TryGetValue(validIndex, out var validOriginNodeIndex)) continue;

                        var node = EntityNodes[validOriginNodeIndex];
                        var validOriginCoords = node.Coordinates;
                        if (validOriginCoords.DistanceTo(nodeCoords) <= buildingBiome.PoissonDiscSampling.MinDistance)
                        {
                            ValidOrigins.Remove(validIndex);
                            buildingGen.DecrementValidOriginCountCurrent();
                        }
                    }

                    BuildingGens[buildingBiomeIndex] = buildingGen;
                }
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
                    !ValidGrid.ContainsKey(buildingBiomeIndex * EntityCount + centerIndex))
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
                        !ValidGrid.ContainsKey(buildingBiomeIndex * EntityCount + footprintNodeIndex))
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
    }
}