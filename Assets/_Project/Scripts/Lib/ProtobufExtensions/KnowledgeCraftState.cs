

namespace BitCraft.Spacetime
{
    public partial class KnowledgeCraftState
    {
        public static KnowledgeCraftState Get(ulong EntityId)
        {
            return SpacetimeService.conn.Db.KnowledgeCraftState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out KnowledgeCraftState result)
        {
            result = SpacetimeService.conn.Db.KnowledgeCraftState.EntityId.Find(EntityId);
            return result != null;
        }
    }
}


