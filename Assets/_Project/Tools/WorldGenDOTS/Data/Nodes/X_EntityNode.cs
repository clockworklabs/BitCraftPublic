using System.Runtime.CompilerServices;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions.Resource;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

namespace BitCraft._Project.Tools.WorldGenDOTS.Data.Nodes
{
    /// <summary>
    /// DOTS translation for <see cref="X_EntityNode"/>
    /// </summary>
    public struct X_EntityNode
    {
        public bool HasBuilding => _buildingDataId >= 0;
        public bool HasResource => _resourceDataId >= 0;

        public HexCoordinates Coordinates;

        private int _buildingDataId;
        public int BuildingDataId => _buildingDataId;

        private int _resourceDataId;
        public int ResourceDataId => _resourceDataId;

        // True if this is the center of the resource
        private bool _isResourceCenter;
        public bool IsResourceCenter => _isResourceCenter;

        private int3 _terrainNodeIds;
        public int3 TerrainNodeIds => _terrainNodeIds;

        public void SetTerrainNodeIds(int nodeId1, int nodeId2, int nodeId3)
        {
            SetTerrainNodeIds(new int3(nodeId1, nodeId2, nodeId3));
        }

        public void SetTerrainNodeIds(int3 terrainNodeIds)
        {
            _terrainNodeIds = terrainNodeIds;
        }

        public void SetBuildingDataId(int buildingDataId)
        {
            _buildingDataId = buildingDataId;
        }

        public void SetResourceDataId(int resourceDataId, bool isCenter = false)
        {
            _resourceDataId = resourceDataId;
            _isResourceCenter = isCenter;
        }

        /// <summary>
        /// DOTS translation for WorldGraph.EntityIsUnevenTerrain
        /// </summary>
        /// <param name="terrainNodes"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsUnevenTerrain(NativeArray<X_TerrainNode> terrainNodes, int maxElevation)
        {
            var e0 = TerrainNodeIds.x >= 0 ? terrainNodes[TerrainNodeIds.x].Elevation : -1;
            var e1 = TerrainNodeIds.y >= 0 ? terrainNodes[TerrainNodeIds.y].Elevation : -1;
            var e2 = TerrainNodeIds.z >= 0 ? terrainNodes[TerrainNodeIds.z].Elevation : -1;
            var max = math.max(math.max(e0, e1), e2);
            var min = math.min(math.min(e0, e1), e2);
            return max - min > maxElevation;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="terrainNodes"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsUnevenWaterLevel(NativeArray<X_TerrainNode> terrainNodes)
        {
            var e0 = TerrainNodeIds.x >= 0 ? terrainNodes[TerrainNodeIds.x].WaterLevel : short.MaxValue;
            var e1 = TerrainNodeIds.y >= 0 ? terrainNodes[TerrainNodeIds.y].WaterLevel : short.MaxValue;
            var e2 = TerrainNodeIds.z >= 0 ? terrainNodes[TerrainNodeIds.z].WaterLevel : short.MaxValue;

            return e0 != e1 || e1 != e2;
        }

        /// <summary>
        /// DOTS translation for WorldGraph.EntityGetElevation
        /// </summary>
        /// <param name="terrainNodes"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public short GetElevation(NativeArray<X_TerrainNode> terrainNodes)
        {
            var e0 = TerrainNodeIds.x >= 0 ? terrainNodes[TerrainNodeIds.x].Elevation : (short)-1;
            return e0;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="terrainNodes"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int3 GetElevations(NativeArray<X_TerrainNode> terrainNodes)
        {
            var e0 = TerrainNodeIds.x >= 0 ? terrainNodes[TerrainNodeIds.x].Elevation : short.MaxValue;
            var e1 = TerrainNodeIds.y >= 0 ? terrainNodes[TerrainNodeIds.y].Elevation : short.MaxValue;
            var e2 = TerrainNodeIds.z >= 0 ? terrainNodes[TerrainNodeIds.z].Elevation : short.MaxValue;

            return new int3(e0, e1, e2);
        }

        /// <summary>
        /// DOTS translation for WorldGraph.EntityIsUnderwater
        /// </summary>
        /// <param name="terrainNodes"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool AnyUnderwater(NativeArray<X_TerrainNode> terrainNodes)
        {
            var w1 = TerrainNodeIds.x < 0 || terrainNodes[TerrainNodeIds.x].Water;
            var w2 = TerrainNodeIds.y < 0 || terrainNodes[TerrainNodeIds.y].Water;
            var w3 = TerrainNodeIds.z < 0 || terrainNodes[TerrainNodeIds.z].Water;
            return w1 || w2 || w3;
        }

        /// <summary>
        /// A more restrictive underwater check where all terrain nodes must be water to be underwater.
        /// </summary>
        /// <param name="terrainNodes"></param>
        /// <returns></returns>
        public bool AllUnderwater(NativeArray<X_TerrainNode> terrainNodes)
        {
            var w1 = TerrainNodeIds.x < 0 || terrainNodes[TerrainNodeIds.x].Water;
            var w2 = TerrainNodeIds.y < 0 || terrainNodes[TerrainNodeIds.y].Water;
            var w3 = TerrainNodeIds.z < 0 || terrainNodes[TerrainNodeIds.z].Water;
            return w1 && w2 && w3;
        }

        /// <summary>
        /// DOTS translation for WorldGraph.EntityWaterLevel
        /// </summary>
        /// <param name="terrainNodes"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public short WaterLevel(NativeArray<X_TerrainNode> terrainNodes)
        {
            var e0 = TerrainNodeIds.x >= 0 ? terrainNodes[TerrainNodeIds.x].WaterLevel : short.MaxValue;
            var e1 = TerrainNodeIds.y >= 0 ? terrainNodes[TerrainNodeIds.y].WaterLevel : short.MaxValue;
            var e2 = TerrainNodeIds.z >= 0 ? terrainNodes[TerrainNodeIds.z].WaterLevel : short.MaxValue;

            return (short)math.min(e0, (math.min(e1, e2)));
        }

        /// <summary>
        /// Gets water levels of all nodes
        /// </summary>
        /// <param name="terrainNodes"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int3 WaterLevels(NativeArray<X_TerrainNode> terrainNodes)
        {
            var e0 = TerrainNodeIds.x >= 0 ? terrainNodes[TerrainNodeIds.x].WaterLevel : short.MaxValue;
            var e1 = TerrainNodeIds.y >= 0 ? terrainNodes[TerrainNodeIds.y].WaterLevel : short.MaxValue;
            var e2 = TerrainNodeIds.z >= 0 ? terrainNodes[TerrainNodeIds.z].WaterLevel : short.MaxValue;

            return new int3(e0, e1, e2);
        }

        /// <summary>
        /// DOTS translation for WorldGraph.EntityWaterDepth
        /// </summary>
        /// <param name="terrainNodes"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public short WaterDepth(NativeArray<X_TerrainNode> terrainNodes)
        {
            return (short)(WaterLevel(terrainNodes) - GetElevation(terrainNodes));
        }

        /// <summary>
        /// DOTS translation for WorldGraph.EntityGetBiomeValue
        /// </summary>
        /// <param name="biomeIndex"></param>
        /// <param name="biomesMultipliers"></param>
        /// <param name="biomeCount"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float GetBiomeValue(int biomeIndex,
            NativeArray<float> biomesMultipliers, int biomeCount)
        {
            //ignore if invalid index
            if (biomeIndex < 0)
            {
                return 0;
            }

            //ignore if invalid node x
            var terrainNodeId = TerrainNodeIds.x;
            if (terrainNodeId < 0)
            {
                return 0;
            }

            //find start index for terrain node
            var biomeMultiplierStartIndex = terrainNodeId * biomeCount;
            var multiplierIndex = biomeMultiplierStartIndex + biomeIndex;

            //ignore negative multiplier
            var biomeMultiplier = biomesMultipliers[multiplierIndex];
            if (biomeMultiplier <= 0)
            {
                return 0;
            }

            //sum node biome multipliers
            var totalBiomesMultipliers = 0f;
            for (int i = 0; i < biomeCount; i++)
            {
                //ignore negative
                multiplierIndex = biomeMultiplierStartIndex + i;
                var mult = biomesMultipliers[multiplierIndex];
                if (mult < 0)
                {
                    continue;
                }

                totalBiomesMultipliers += mult;
            }

            //divide biome multiplier by node biome multipliers
            biomeMultiplier /= totalBiomesMultipliers;

            return biomeMultiplier;
        }

        /// <summary>
        /// DOTS translation for WorldGraph.EntityNode.IsValidElevation
        /// </summary>
        /// <param name="resourceDetails"></param>
        /// <param name="terrainNodes"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsValidElevation(X_ResourceDetails resourceDetails, NativeArray<X_TerrainNode> terrainNodes)
        {
            if (IsUnevenTerrain(terrainNodes, resourceDetails.SpawnsOnUnevenTerrain))
            {
                return false;
            }

            var isUnderwater = AnyUnderwater(terrainNodes);
            if (isUnderwater)
            {
                //don't spawn on uneven water level
                if (IsUnevenWaterLevel(terrainNodes))
                {
                    return false;
                }

                //make sure all positions are underwater
                if (resourceDetails.SpawnsInWater &&
                    AllUnderwater(terrainNodes))
                {
                    //make sure water is correct depth
                    var depth = WaterDepth(terrainNodes);
                    if (depth >= resourceDetails.WaterDepthRange.x &&
                        depth <= resourceDetails.WaterDepthRange.y)
                    {
                        return true;
                    }
                }
            }
            else
            {
                if (resourceDetails.SpawnsOnLand)
                {
                    var elevation = GetElevation(terrainNodes);
                    var waterLevel = WaterLevel(terrainNodes);
                    var elevationMinusWaterLevel = elevation - waterLevel;

                    if (elevationMinusWaterLevel >= resourceDetails.LandElevationRange.x &&
                        elevationMinusWaterLevel <= resourceDetails.LandElevationRange.y)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector3 GetWorldPosition(NativeArray<X_TerrainNode> terrainNodes)
        {
            return Coordinates.ToCenterPosition(false, GetElevation(terrainNodes));
        }
    }
}