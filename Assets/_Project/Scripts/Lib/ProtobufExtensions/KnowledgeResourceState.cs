

namespace BitCraft.Spacetime
{
    public partial class KnowledgeResourceState
    {
        public static KnowledgeResourceState Get(ulong EntityId)
        {
            return SpacetimeService.conn.Db.KnowledgeResourceState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out KnowledgeResourceState result)
        {
            result = SpacetimeService.conn.Db.KnowledgeResourceState.EntityId.Find(EntityId);
            return result != null;
        }
    }
}


