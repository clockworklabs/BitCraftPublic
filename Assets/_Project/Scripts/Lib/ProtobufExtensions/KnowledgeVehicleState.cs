

namespace BitCraft.Spacetime
{
    public partial class KnowledgeDeployableState
    {
        public static KnowledgeDeployableState Get(ulong EntityId)
        {
            return SpacetimeService.conn.Db.KnowledgeDeployableState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out KnowledgeDeployableState result)
        {
            result = SpacetimeService.conn.Db.KnowledgeDeployableState.EntityId.Find(EntityId);
            return result != null;
        }
    }
}

