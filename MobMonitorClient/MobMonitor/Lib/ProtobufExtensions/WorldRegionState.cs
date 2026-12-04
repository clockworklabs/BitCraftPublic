using System;
using System.Diagnostics;
using MobMonitorClient.MobMonitor;

namespace BitCraft.Spacetime
{
    public partial class WorldRegionState
    {
        public int RegionMaxChunkX => RegionMinChunkX + RegionWidthChunks;
        public int RegionMaxChunkZ => RegionMinChunkZ + RegionHeightChunks;
        public int WorldWidthChunks => RegionWidthChunks * RegionCountSqrt;
        public int WorldHeightChunks => RegionHeightChunks * RegionCountSqrt;
        public int WorldChunksCount => RegionWidthChunks * RegionHeightChunks * RegionCount;

        private static WorldRegionState _region;
        public static WorldRegionState Region
        {
            get
            {
                _region ??= SpacetimeRegionService.Conn.Db.WorldRegionState.Id.Find(0);
                return _region;
            }
        }
    }
}
