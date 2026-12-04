namespace BitCraft.Global;

public partial class WorldRegionState
{
    public int RegionMaxChunkX => RegionMinChunkX + RegionWidthChunks;
    public int RegionMaxChunkZ => RegionMinChunkZ + RegionHeightChunks;
    public int WorldWidthChunks => RegionWidthChunks * RegionCountSqrt;
    public int WorldHeightChunks => RegionHeightChunks * RegionCountSqrt;
    public int WorldChunksCount => RegionWidthChunks * RegionHeightChunks * RegionCount;

    public static WorldRegionState Region => SpacetimeService.GlobalConnection.Db.WorldRegionState.Id.Find(0);
}