namespace BitCraft.Spacetime
{
    public partial class HealthState
    {
        public static HealthState Get(ulong entityId) => SpacetimeService.conn.Db.HealthState.EntityId.Find(entityId);
        public static bool TryGet(ulong entityId, out HealthState result)
        {
            result = Get(entityId);
            return result != null;
        }

        public static float GetHealth(ulong entityId) => Get(entityId)?.Health ?? 0;
    }
}