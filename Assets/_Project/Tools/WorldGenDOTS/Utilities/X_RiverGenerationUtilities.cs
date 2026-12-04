using System.Runtime.CompilerServices;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Pathfinding;
using Unity.Collections;

namespace BitCraft._Project.Tools.WorldGenDOTS.Utilities
{
    public class X_RiverGenerationUtilities
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float GetPathfindingCosts(NativeList<X_PathfindingCostByElevationDifferenceRange> costs, int elevationDifference,
            int startIndex, int length)
        {
            for (int i = 0; i < length; i++)
            {
                var pathfindingCost = costs[startIndex + i];
                if (elevationDifference >= pathfindingCost.ElevationDifferenceRange.x &&
                    elevationDifference <= pathfindingCost.ElevationDifferenceRange.y)
                {
                    return pathfindingCost.PathfindingCosts;
                }
            }

            return 0f;
        }
    }
}