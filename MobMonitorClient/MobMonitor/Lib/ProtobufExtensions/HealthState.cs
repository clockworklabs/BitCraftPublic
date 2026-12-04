

namespace BitCraft.Spacetime
{
    public partial class HealthState
    {
        public static float GetHealth(ulong EntityId)
        {
            return SpacetimeRegionService.Conn.Db.HealthState.EntityId.Find(EntityId)?.Health ?? 0;
        }

        public static HealthState Get(ulong EntityId)
        {
            return SpacetimeRegionService.Conn.Db.HealthState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out HealthState result)
        {
            result = Get(EntityId);
            return result != null;
        }
    }
}

