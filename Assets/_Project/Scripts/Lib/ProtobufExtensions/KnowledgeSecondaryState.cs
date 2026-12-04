

namespace BitCraft.Spacetime
{
    public partial class KnowledgeSecondaryState
    {
        public static KnowledgeSecondaryState Get(ulong EntityId)
        {
            return SpacetimeService.conn.Db.KnowledgeSecondaryState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out KnowledgeSecondaryState result)
        {
            result = SpacetimeService.conn.Db.KnowledgeSecondaryState.EntityId.Find(EntityId);
            return result != null;
        }
    }
}


