

namespace BitCraft.Spacetime
{
    public partial class KnowledgeEnemyState
    {
        public static KnowledgeEnemyState Get(ulong EntityId)
        {
            return SpacetimeService.conn.Db.KnowledgeEnemyState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out KnowledgeEnemyState result)
        {
            result = SpacetimeService.conn.Db.KnowledgeEnemyState.EntityId.Find(EntityId);
            return result != null;
        }
    }
}


