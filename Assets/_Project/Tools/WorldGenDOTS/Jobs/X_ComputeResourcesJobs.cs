using BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions.Resource;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Nodes;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Noise;
using BitCraft._Project.Tools.WorldGenDOTS.Utilities;
using BitCraft.Spacetime;
using BitCraft.WorldGeneration_4_0;
using lisandroct.Core.Utils;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace BitCraft._Project.Tools.WorldGenDOTS.Jobs
{
    public class X_ComputeResourcesJobs
    {
        /// <summary>
        /// todo, this can probably be merged in a job when computing buildings.
        /// </summary>
        [BurstCompile]
        public struct InitializeTakenGridJob : IJobParallelFor
        {
            [NativeDisableParallelForRestriction] public NativeArray<bool> TakenGrid;
            [ReadOnly] public NativeArray<X_EntityNode> EntityNodes;

            public void Execute(int index)
            {
                var entityNode = EntityNodes[index];
                TakenGrid[index] = entityNode.HasBuilding;
            }
        }

        /// <summary>
        /// DOTS translation for WorldGraph.ComputeResources
        /// </summary>
        [BurstCompile]
        public struct ComputeResourcesJob : IJob
        {
            [NativeDisableParallelForRestriction] public NativeArray<bool> TakenGrid;
            [NativeDisableParallelForRestriction] public NativeArray<X_EntityNode> EntityNodes;
            [ReadOnly] public NativeArray<X_TerrainNode> TerrainNodes;
            [ReadOnly] public NativeArray<X_ResourceDefinition> ResourceDefinitions;

            [NativeDisableParallelForRestriction] public NativeList<X_ResourceBiome> ResourceBiomes;
            [ReadOnly] public NativeList<HexCoordinates> ClumpResourceFootprints;
            [ReadOnly] public NativeList<HexCoordinates> ResourceFootprints;
            [NativeDisableParallelForRestriction] public NativeParallelHashMap<int, X_ResourceData> ResourceDatas;
            [NativeDisableParallelForRestriction] public NativeParallelHashMap<int, X_ResourceClump> ResourceClumps;

            [ReadOnly] public NativeArray<float> BiomeMultipliers;

            [ReadOnly] public NativeArray<HexDirection> HexDirectionsFlat;
            [ReadOnly] public NativeArray<HexDirection> HexDirectionsAll;
            public Seed ResourceMapSeed;

            public int EntityCount;
            public int BiomeCount;
            public int EntityWidth;
            public int EntityDepth;
            public int HexDirectionsFlatLength;
            public int HexDirectionsAllLength;
            public int ResourcesCount;
            [ReadOnly] public NativeArray<X_NoiseData> SimplexNoise;
            [ReadOnly] public NativeArray<X_Contribution2> All;
            [ReadOnly] public NativeArray<float2> OctaveOffsets;
            [ReadOnly] public NativeArray<X_Contribution2> Lookup2D;
            [ReadOnly] public NativeList<X_ClumpResource> ResourceClumpResources;
            [ReadOnly] public NativeArray<int2> ResourceClumpResourceOffsets;
            [ReadOnly] public NativeArray<int> ResourceClumpResourceDirections;
            [ReadOnly] public NativeParallelHashMap<int, X_ResourceInfo> ResourceInfos;

            public int DebugIndex;

            public void Execute()
            {
                var mapRandom = new X_CommonRNG(ResourceMapSeed.Value);
                var resourceCenterPositions = new NativeList<HexCoordinates>(Allocator.Temp);

                //set debug index
                DebugIndex = math.min(DebugIndex, ResourcesCount - 1);
                var debug = DebugIndex >= 0;

                var indexEnd = debug ? DebugIndex + 1 : ResourcesCount;
                for (int i = 0; i < indexEnd; i++)
                {
                    var mapSeed = mapRandom.Int(int.MinValue, int.MaxValue);
                    if (debug && i < DebugIndex)
                    {
                        continue;
                    }

                    var resource = ResourceDefinitions[i];
                    var biomeStartIndex = resource.BiomeStartIndex;

                    for (int rbi = 0; rbi < resource.BiomeCount; rbi++)
                    {
                        var resourceBiome = ResourceBiomes[biomeStartIndex + rbi];

                        //ignore if 0 chance or null biome
                        if (resourceBiome.Chance <= 0 ||
                            resourceBiome.BiomeIndex < 0 ||
                            ResourceDefinitions[resourceBiome.ResourceIndex].ResourceDetails.ClumpId <= 0)
                        {
                            continue;
                        }

                        var seed = resourceBiome.Noise.Seed + mapSeed;
                        var random = new X_CommonRNG(seed);
                        var noiseThreshold = resourceBiome.NoiseThreshold;
                        var biomeIndex = resourceBiome.BiomeIndex;
                        var noiseDetails = resourceBiome.Noise;
                        var chance = resourceBiome.Chance;

                        for (int j = 0; j < EntityCount; j++)
                        {
                            var node = EntityNodes[j];

                            //already has building or resource, or not valid elevation
                            if (node.HasBuilding ||
                                node.HasResource ||
                                !node.IsValidElevation(resource.ResourceDetails, TerrainNodes))
                            {
                                continue;
                            }

                            //not in biome?
                            var biomeMultiplier = node.GetBiomeValue(biomeIndex, BiomeMultipliers, BiomeCount);
                            if (biomeMultiplier <= 0)
                            {
                                continue;
                            }

                            var coords = node.Coordinates.Scale(1 / 3f);
                            var offsetCoords = coords.ToOffsetCoordinates();

                            //noise outside threshold
                            var noiseOffset = noiseDetails.GetOffset(100000f);
                            resourceBiome.SetNoise(noiseDetails);
                            ResourceBiomes[rbi] = resourceBiome;

                            var noise = X_Noise.Get(new float2(offsetCoords.X, offsetCoords.Z), noiseDetails.Scale,
                                noiseDetails.Octaves, noiseDetails.Persistance,
                                noiseDetails.Lacunarity, noiseOffset,
                                SimplexNoise, Lookup2D, All, OctaveOffsets);
                            if (noise < noiseThreshold.x ||
                                noise > noiseThreshold.y)
                            {
                                noise = 0;
                            }

                            //no noise value
                            noise = noise.Map(noiseThreshold.x, noiseThreshold.y, 0, 1);
                            if (noise <= 0)
                            {
                                continue;
                            }

                            //randomly ignore
                            var place = random.Bool(noise * chance * biomeMultiplier);
                            if (!place)
                            {
                                continue;
                            }

                            // for larger footprints, pick a random orientation and try placing every resource in the clump
                            // if the orientation fails, rotate until we looped back at the original index.
                            var randDirIndex = mapRandom.Int(HexDirectionsFlatLength);
                            var dir = HexDirectionsFlat[randDirIndex];
                            var valid = false;

                            var clump = ResourceClumps[resource.ResourceDetails.ClumpId];
                            var footprintStartIndex = clump.FootprintStartIndex;
                            var footprintCount = clump.FootprintCount;

                            for (var d = 0; d < HexDirectionsFlatLength; d++)
                            {
                                // Attempt placement
                                if (IsValidFootprint(resource, node, dir, clump))
                                {
                                    valid = true;
                                    break;
                                }

                                // If failed, rotate and try again (unless it's a single footprint centered footprint)
                                if (footprintCount == 0 ||

                                    (footprintCount == 1 &&
                                     ClumpResourceFootprints[footprintStartIndex].X == 0 &&
                                     ClumpResourceFootprints[footprintStartIndex].Z == 0))
                                {
                                    break;
                                }

                                dir = dir.Next();
                            }

                            //not valid, continue
                            if (!valid)
                            {
                                continue;
                            }

                            var coordinates = node.Coordinates;
                            var clumpResourceIdStartIndex = clump.ResourceIdStartIndex;
                            var clumpResourceIdCount = clump.ResourceIdCount;

                            //add each clump resource at each clump resource footprint position
                            for (int ii = 0; ii < clumpResourceIdCount; ii++)
                            {
                                var index = clumpResourceIdStartIndex + ii;
                                var clumpResource = ResourceClumpResources[index];
                                var clumpResourceResourceId = clumpResource.ResourceId;
                                var offset = ResourceClumpResourceOffsets[index];
                                var resourceDir = ResourceClumpResourceDirections[index];
                                var resourceInfo = ResourceInfos[clumpResourceResourceId];

                                //if the resource has a footprint, use that
                                if (resourceInfo.FootprintCount > 0)
                                {
                                    var resourceFootprintStartIndex = resourceInfo.FootprintStartIndex;
                                    for (int k = 0; k < resourceInfo.FootprintCount; k++)
                                    {
                                        var resFootprintDelta = ResourceFootprints[resourceFootprintStartIndex + k];
                                        TryAddResourceAtLocalPosition(resourceBiome.ResourceIndex, resFootprintDelta,
                                            coordinates, offset, dir,
                                            resourceDir, ref mapRandom, clumpResourceResourceId, resourceCenterPositions);
                                    }
                                }
                                //otherwise, just use the resource position
                                else
                                {
                                    // 0,0 by default
                                    TryAddResourceAtLocalPosition(resourceBiome.ResourceIndex, new HexCoordinates(),
                                        coordinates, offset, dir,
                                        resourceDir, ref mapRandom, clumpResourceResourceId, resourceCenterPositions);
                                }
                            }
                        }
                    }
                }

                resourceCenterPositions.Dispose();
            }

            /// <summary>
            /// 
            /// </summary>
            /// <param name="resourceIndex"></param>
            /// <param name="resFootprintDelta"></param>
            /// <param name="coordinates"></param>
            /// <param name="offset"></param>
            /// <param name="dir"></param>
            /// <param name="resourceDir"></param>
            /// <param name="mapRandom"></param>
            /// <param name="resourceId"></param>
            /// <param name="resourceCenterPositions"></param>
            private void TryAddResourceAtLocalPosition(int resourceIndex, HexCoordinates resFootprintDelta, HexCoordinates coordinates,
                int2 offset, HexDirection dir, int resourceDir, ref X_CommonRNG mapRandom, int resourceId,
                NativeList<HexCoordinates> resourceCenterPositions)
            {
                //find taken node and update taken grid
                var delta = resFootprintDelta +
                            new HexCoordinates(offset.x, offset.y, Dimensions.OVERWORLD);
                var takenCoordinates =
                    new HexCoordinates(coordinates.X + delta.X, coordinates.Z + delta.Z,
                        Dimensions.OVERWORLD).RotateAround(coordinates, (int)dir / 2);
                var takenIndex =
                    X_HexCoordinates.GetIndex(takenCoordinates, EntityWidth, EntityDepth);
                TakenGrid[takenIndex] = true;

                var takenNode = EntityNodes[takenIndex];
                var isCenter = resFootprintDelta.X == 0 && resFootprintDelta.Z == 0;

                //get direction
                var hexDirection = dir;
                if (resourceDir == -1)
                {
                    var dirIndex = mapRandom.Int(HexDirectionsFlatLength);
                    hexDirection = HexDirectionsFlat[dirIndex];
                }
                else
                {
                    hexDirection = hexDirection.Next(resourceDir);
                }

                //add resource data
                var resourceData =
                    new X_ResourceData(isCenter ? resourceIndex : -1, hexDirection, true, resourceId);
                if (!ResourceDatas.TryAdd(takenIndex, resourceData))
                {
                    ResourceDatas[takenIndex] = resourceData;
                }

                //set resource data id and update entity node
                takenNode.SetResourceDataId(takenIndex, isCenter);
                EntityNodes[takenIndex] = takenNode;

                //add taken position
                if (isCenter)
                {
                    resourceCenterPositions.Add(takenCoordinates);
                }
            }

            /// <summary>
            /// Determine if the footprint of a resource clump is valid.
            /// </summary>
            /// <param name="resourceDefinition"></param>
            /// <param name="centerNode"></param>
            /// <param name="direction"></param>
            /// <param name="clump"></param>
            /// <returns></returns>
            bool IsValidFootprint(X_ResourceDefinition resourceDefinition,
                X_EntityNode centerNode, HexDirection direction, X_ResourceClump clump)
            {
                var center = centerNode.Coordinates;
                var centerNodeElevations = centerNode.GetElevations(TerrainNodes);
                var centerNodeWaterLevels = centerNode.WaterLevels(TerrainNodes);
                var resourceDetails = resourceDefinition.ResourceDetails;
                var clumpResourceCount = clump.ResourceIdCount;
                var clumpResourceIdStartIndex = clump.ResourceIdStartIndex;

                //iterate over each resource and test its footprint
                for (int i = 0; i < clumpResourceCount; i++)
                {
                    var index = clumpResourceIdStartIndex + i;
                    var clumpResource = ResourceClumpResources[index];
                    var clumpSpawnOffset = ResourceClumpResourceOffsets[index];
                    var clumpResourceFootprintStartIndex = clumpResource.ClumpFootprintStartIndex;
                    var clumpResourceInfo = ResourceInfos[clumpResource.ResourceId];
                    var footprintTestElevation = int.MaxValue;

                    //the clump footprint always contains at least 0,0 (to avoid an extra int value in clump resource)
                    var clumpFootprintCount = clumpResourceInfo.FootprintCount;
                    if (clumpFootprintCount > 0)
                    {
                        for (int j = 0; j < clumpFootprintCount; j++)
                        {
                            //note: offset calculated ahead of time
                            var footprintDelta = ClumpResourceFootprints[clumpResourceFootprintStartIndex + j];
                            var delta = footprintDelta;

                            if (!ValidFootprintPosition(center, delta, clumpSpawnOffset, centerNodeElevations, centerNodeWaterLevels,
                                    resourceDetails, clumpResourceCount, direction, footprintTestElevation,
                                    out footprintTestElevation)) return false;
                        }
                    }
                    else
                    {
                        if (!ValidFootprintPosition(center, new HexCoordinates(), clumpSpawnOffset, centerNodeElevations,
                                centerNodeWaterLevels,
                                resourceDetails, clumpResourceCount, direction, footprintTestElevation,
                                out footprintTestElevation)) return false;
                    }
                }

                return true;
            }

            private bool ValidFootprintPosition(HexCoordinates center, HexCoordinates resFootprintDelta, int2 clumpSpawnOffset, int3 centerNodeElevations,
                int3 centerNodeWaterLevels, X_ResourceDetails resourceDetails, int clumpResourceCount, HexDirection direction, int footprintTestElevation, out int footprintTestElevationOut)
            {
                footprintTestElevationOut = footprintTestElevation;

                var delta = resFootprintDelta +
                            new HexCoordinates(clumpSpawnOffset.x, clumpSpawnOffset.y, Dimensions.OVERWORLD);

                var footprintCoordinates =
                    new HexCoordinates(center.X + delta.X, center.Z + delta.Z,
                        Dimensions.OVERWORLD).RotateAround(center, (int)direction / 2);

                //make sure entity node exists at position
                var footprintEntityNodeIndex =
                    X_HexCoordinates.GetIndex(footprintCoordinates, EntityWidth, EntityDepth);
                if (footprintEntityNodeIndex < 0)
                {
                    return false;
                }

                //check uneven terrain
                var footprintNode = EntityNodes[footprintEntityNodeIndex];
                if (resourceDetails.SpawnsOnUnevenTerrain != 0)
                {
                    // TODO => Add elevation min max checks here?

                    //only check if more than one resource in clump
                    if (clumpResourceCount > 1)
                    {
                        if (!footprintNode.AnyUnderwater(TerrainNodes))
                        {
                            //check all footprints have same elevation
                            if (!resourceDetails.ClumpResourcesSpawnOnUnevenTerrain)
                            {
                                //check uneven terrain
                                if (footprintNode.IsUnevenTerrain(TerrainNodes, resourceDetails.SpawnsOnUnevenTerrain))
                                {
                                    return false;
                                }

                                //make sure even elevation is equal for each resource in clump
                                var footprintTerrainNodeElevations = footprintNode.GetElevations(TerrainNodes);

                                //compare against test value
                                if (footprintTestElevationOut == int.MaxValue)
                                {
                                    //x is equivalent to GetElevation
                                    footprintTestElevationOut = footprintTerrainNodeElevations.x;
                                }
                                //note: we know all elevations are equal due to uneven check above
                                else if (math.abs(footprintTerrainNodeElevations.x - footprintTestElevation) > resourceDetails.SpawnsOnUnevenTerrain)
                                {
                                    return false;
                                }
                            }
                        }
                    }
                }
                //make sure terrain is even if cannot spawn on uneven terrain
                else if (!footprintNode.GetElevations(TerrainNodes).Equals(centerNodeElevations))
                {
                    return false;
                }

                //make sure water level is even
                if (footprintNode.AnyUnderwater(TerrainNodes) &&
                    !centerNodeWaterLevels.Equals(footprintNode.WaterLevels(TerrainNodes)))
                {
                    return false;
                }

                //check existing resource, building, and valid elevation
                if (footprintNode.HasBuilding ||
                    footprintNode.HasResource ||
                    !footprintNode.IsValidElevation(resourceDetails, TerrainNodes))
                {
                    return false;
                }

                return true;
            }
        }
    }
}