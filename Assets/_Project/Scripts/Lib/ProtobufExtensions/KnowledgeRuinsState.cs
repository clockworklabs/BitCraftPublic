

namespace BitCraft.Spacetime
{
    public partial class KnowledgeRuinsState
    {
        public static KnowledgeRuinsState Get(ulong EntityId)
        {
            return SpacetimeService.conn.Db.KnowledgeRuinsState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out KnowledgeRuinsState result)
        {
            result = SpacetimeService.conn.Db.KnowledgeRuinsState.EntityId.Find(EntityId);
            return result != null;
        }
    }
}


