namespace BitCraft.Spacetime
{
    public partial class EnemyMobMonitorState
    {
        public static EnemyMobMonitorState Get(ulong EntityId)
        {
            return SpacetimeRegionService.Conn.Db.EnemyMobMonitorState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out EnemyMobMonitorState result)
        {
            result = Get(EntityId);
            return result != null;
        }

        public EnemyDesc Description => EnemyDesc.Get(EnemyType);
    }
}

