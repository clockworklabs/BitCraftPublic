using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class RegionExplorationInfo
    {
        public static int AchievementWorldChunkCount
        {
            get
            {
                var region = WorldRegionState.Region;
                if (region == null)
                {
                    return 0;
                }

                var chunksPerRegion = region.RegionWidthChunks * region.RegionHeightChunks;
                var excludedRegionCount = SpacetimeService.conn.Db.RegionExplorationInfo.Iter()
                    .Count(info => !info.CountsTowardAchievements && info.RegionId >= 1 && info.RegionId <= region.RegionCount);
                var eligibleRegionCount = region.RegionCount - excludedRegionCount;

                return eligibleRegionCount * chunksPerRegion;
            }
        }
    }
}