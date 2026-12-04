

namespace BitCraft.Spacetime
{
    public partial class KnowledgeExtractState
    {
        public static KnowledgeExtractState Get(ulong EntityId)
        {
            return SpacetimeService.conn.Db.KnowledgeExtractState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out KnowledgeExtractState result)
        {
            result = SpacetimeService.conn.Db.KnowledgeExtractState.EntityId.Find(EntityId);
            return result != null;
        }
    }
}


