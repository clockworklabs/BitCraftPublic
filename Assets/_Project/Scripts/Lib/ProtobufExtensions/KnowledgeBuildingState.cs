

namespace BitCraft.Spacetime
{
    public partial class KnowledgeBuildingState
    {
        public static KnowledgeBuildingState Get(ulong EntityId)
        {
            return SpacetimeService.conn.Db.KnowledgeBuildingState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out KnowledgeBuildingState result)
        {
            result = SpacetimeService.conn.Db.KnowledgeBuildingState.EntityId.Find(EntityId);
            return result != null;
        }
    }
}


