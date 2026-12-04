namespace BitCraft.Spacetime
{
    public partial class BarterStallState
    {
        public static BarterStallState Get(ulong entityId)
        {
            return SpacetimeService.conn.Db.BarterStallState.EntityId.Find(entityId);
        }

        public static bool TryGet(ulong entityId, out BarterStallState result)
        {
            result = Get(entityId);
            return result != null;
        }
    }
}
