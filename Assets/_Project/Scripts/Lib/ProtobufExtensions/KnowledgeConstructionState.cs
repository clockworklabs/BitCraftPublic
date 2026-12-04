

namespace BitCraft.Spacetime
{
    public partial class KnowledgeConstructionState
    {
        public static KnowledgeConstructionState Get(ulong EntityId)
        {
            return SpacetimeService.conn.Db.KnowledgeConstructionState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out KnowledgeConstructionState result)
        {
            result = SpacetimeService.conn.Db.KnowledgeConstructionState.EntityId.Find(EntityId);
            return result != null;
        }
    }
}


