

namespace BitCraft.Spacetime
{
    public partial class KnowledgeCargoState
    {
        public static KnowledgeCargoState Get(ulong EntityId)
        {
            return SpacetimeService.conn.Db.KnowledgeCargoState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out KnowledgeCargoState result)
        {
            result = SpacetimeService.conn.Db.KnowledgeCargoState.EntityId.Find(EntityId);
            return result != null;
        }
    }
}


