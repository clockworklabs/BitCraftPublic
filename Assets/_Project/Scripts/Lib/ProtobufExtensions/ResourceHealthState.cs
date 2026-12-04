namespace BitCraft.Spacetime
{
    public partial class ResourceHealthState
    {
        public static ResourceHealthState Get(ulong entityId) => SpacetimeService.conn.Db.ResourceHealthState.EntityId.Find(entityId);
        public static bool TryGet(ulong entityId, out ResourceHealthState result)
        {
            result = Get(entityId);
            return result != null;
        }

        public static int GetHealth(ulong entityId) => Get(entityId)?.Health ?? 0;
    }
}