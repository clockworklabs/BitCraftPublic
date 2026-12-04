using System;

namespace BitCraft.Spacetime
{
    public partial class WorldRegionState
    {
        public int RegionMaxChunkX => RegionMinChunkX + RegionWidthChunks - 1;
        public int RegionMaxChunkZ => RegionMinChunkZ + RegionHeightChunks - 1;
        public int WorldWidthChunks => RegionWidthChunks * RegionCountSqrt;
        public int WorldHeightChunks => RegionHeightChunks * RegionCountSqrt;
        public int WorldChunksCount => RegionWidthChunks * RegionHeightChunks * RegionCount;

        // We should probably cache this
        public static WorldRegionState Region { get { return SpacetimeService.conn?.Db.WorldRegionState.Id.Find(0); } }
    }
}
