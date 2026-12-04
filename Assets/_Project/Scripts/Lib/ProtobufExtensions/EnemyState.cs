namespace BitCraft.Spacetime
{
    public partial class EnemyState
    {
        public static EnemyState Get(ulong EntityId)
        {
            return SpacetimeService.conn.Db.EnemyState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out EnemyState result)
        {
            result = SpacetimeService.conn.Db.EnemyState.EntityId.Find(EntityId);
            return result != null;
        }

        public EnemyDesc Description => EnemyDesc.Get(EnemyType);
    }
}