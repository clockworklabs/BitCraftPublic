using BitCraft.WorldGeneration_4_0.Biomes;
using UnityEngine;

namespace BitCraft._Project.Tools.WorldGenDOTS.Data.Pathfinding
{
    public struct X_PathfindingCostByElevationDifferenceRange
    {
        public Vector2Int ElevationDifferenceRange;
        public float PathfindingCosts;

        public X_PathfindingCostByElevationDifferenceRange(
            RiverGenerationSettings.PathfindingCostByElevationDifferenceRange cost)
        {
            ElevationDifferenceRange = cost.ElevationDifferenceRange;
            PathfindingCosts = cost.PathfindingCosts;
        }
    }
}