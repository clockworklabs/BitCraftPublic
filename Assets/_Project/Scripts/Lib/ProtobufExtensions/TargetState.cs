

namespace BitCraft.Spacetime
{
    public partial class TargetState
    {
        public static TargetState Get(ulong EntityId)
        {
            return SpacetimeService.conn.Db.TargetState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out TargetState result)
        {
            result = SpacetimeService.conn.Db.TargetState.EntityId.Find(EntityId);
            return result != null;
        }
    }
}


