namespace BitCraft.Spacetime
{
    public partial class PortalState
    {
        public static PortalState Get(ulong EntityId)
        {
            return SpacetimeService.conn.Db.PortalState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out PortalState result)
        {
            result = SpacetimeService.conn.Db.PortalState.EntityId.Find(EntityId);
            return result != null;
        }

        public static PortalState TryGet(ulong EntityId)
        {
            TryGet(EntityId, out var portalState);
            return portalState;
        }
    }
}


