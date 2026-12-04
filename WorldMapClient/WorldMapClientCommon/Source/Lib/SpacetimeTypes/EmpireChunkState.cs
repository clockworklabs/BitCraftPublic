namespace BitCraft.Global;

public partial class EmpireChunkState
{
    public static ulong GetEmpireForChunk(ulong chunkIndex) => SpacetimeService.GlobalConnection.Db.EmpireChunkState.ChunkIndex.Find(chunkIndex)?.EmpireEntityId ?? 0;
}
