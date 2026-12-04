

namespace BitCraft.Spacetime
{
    public partial class KnowledgePillarShapingState
    {
        public static KnowledgePillarShapingState Get(ulong EntityId)
        {
            return SpacetimeService.conn.Db.KnowledgePillarShapingState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out KnowledgePillarShapingState result)
        {
            result = SpacetimeService.conn.Db.KnowledgePillarShapingState.EntityId.Find(EntityId);
            return result != null;
        }
    }
}