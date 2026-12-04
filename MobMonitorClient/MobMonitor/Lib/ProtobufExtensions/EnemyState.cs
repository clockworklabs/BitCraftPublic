namespace BitCraft.Spacetime
{
    public partial class EnemyState
    {
        public static EnemyState Get(ulong EntityId)
        {
            return SpacetimeRegionService.Conn.Db.EnemyState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out EnemyState result)
        {
            result = Get(EntityId);
            return result != null;
        }

        public EnemyDesc Description => EnemyDesc.Get(EnemyType);
    }
}

