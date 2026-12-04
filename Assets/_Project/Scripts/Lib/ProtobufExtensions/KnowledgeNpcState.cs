

namespace BitCraft.Spacetime
{
    public partial class KnowledgeNpcState
    {
        public static KnowledgeNpcState Get(ulong EntityId)
        {
            return SpacetimeService.conn.Db.KnowledgeNpcState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out KnowledgeNpcState result)
        {
            result = SpacetimeService.conn.Db.KnowledgeNpcState.EntityId.Find(EntityId);
            return result != null;
        }
    }
}


