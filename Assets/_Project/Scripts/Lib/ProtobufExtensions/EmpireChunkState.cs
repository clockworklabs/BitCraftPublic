using Region = BitCraft.Spacetime;

namespace BitCraft.Global
{
    public partial class EmpireChunkState
    {
        public static EmpireChunkState GetBySmallHexTile(SmallHexTile tile) => GetByChunkIndex(Region.TerrainChunkState.CalculateChunkIndex(tile.ChunkCoordinates));
        public static EmpireChunkState GetByLargeHexTile(LargeHexTile tile) => GetByChunkIndex(Region.TerrainChunkState.CalculateChunkIndex(tile.ChunkCoordinates));
        public static EmpireChunkState GetByTerrainChunk(TerrainChunkState terrainChunk) => SpacetimeService.global.Db.EmpireChunkState.ChunkIndex.Find(terrainChunk.ChunkIndex);
        public static EmpireChunkState GetByChunkIndex(ulong chunkIndex) => SpacetimeService.global.Db.EmpireChunkState.ChunkIndex.Find(chunkIndex);
        public static bool TryGet(ulong chunkIndex, out EmpireChunkState result)
        {
            result = GetByChunkIndex(chunkIndex);
            return result != null;
        }
        public bool IsOwnedExclusively(ulong empireEntityId)
        {
            return EmpireEntityId != 0 && EmpireEntityId == empireEntityId;
        }
    }
}