namespace BitCraft.Spacetime
{
    public partial class KnowledgeClaimState
    {
        public static KnowledgeClaimState Get(ulong entityId) => SpacetimeService.conn.Db.KnowledgeClaimState.EntityId.Find(entityId);
        public static bool TryGet(ulong entityId, out KnowledgeClaimState result)
        {
            result = Get(entityId);
            return result != null;
        }
    }
}