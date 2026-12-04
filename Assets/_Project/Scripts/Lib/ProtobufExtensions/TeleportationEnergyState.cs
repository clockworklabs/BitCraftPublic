namespace BitCraft.Spacetime
{
    public partial class TeleportationEnergyState
    {
        public static TeleportationEnergyState Get(ulong entityId) => SpacetimeService.conn.Db.TeleportationEnergyState.EntityId.Find(entityId);

        public static bool TryGet(ulong entityId, out TeleportationEnergyState result)
        {
            result = Get(entityId);
            return result != null;
        }
    }
}