

namespace BitCraft.Spacetime
{
    public partial class KnowledgePavingState
    {
        public static KnowledgePavingState Get(ulong EntityId)
        {
            return SpacetimeService.conn.Db.KnowledgePavingState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out KnowledgePavingState result)
        {
            result = SpacetimeService.conn.Db.KnowledgePavingState.EntityId.Find(EntityId);
            return result != null;
        }
    }
}


