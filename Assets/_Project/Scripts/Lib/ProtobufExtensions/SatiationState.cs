namespace BitCraft.Spacetime
{
    public partial class SatiationState
    {
        public static SatiationState Get(ulong entityId)
        {
            return SpacetimeService.conn.Db.SatiationState.EntityId.Find(entityId);
        }

        public static bool TryGet(ulong entityId, out SatiationState result)
        {
            result = Get(entityId);
            return result != null;
        }
    }
}
