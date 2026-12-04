

namespace BitCraft.Spacetime
{
    public partial class KnowledgeVaultState
    {
        public static KnowledgeVaultState Get(ulong EntityId)
        {
            return SpacetimeService.conn.Db.KnowledgeVaultState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out KnowledgeVaultState result)
        {
            result = SpacetimeService.conn.Db.KnowledgeVaultState.EntityId.Find(EntityId);
            return result != null;
        }
    }
}


