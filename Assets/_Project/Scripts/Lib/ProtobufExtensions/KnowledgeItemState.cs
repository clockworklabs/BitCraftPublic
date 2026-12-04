

namespace BitCraft.Spacetime
{
    public partial class KnowledgeItemState
    {
        public static KnowledgeItemState Get(ulong EntityId)
        {
            return SpacetimeService.conn.Db.KnowledgeItemState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out KnowledgeItemState result)
        {
            result = SpacetimeService.conn.Db.KnowledgeItemState.EntityId.Find(EntityId);
            return result != null;
        }
    }
}


