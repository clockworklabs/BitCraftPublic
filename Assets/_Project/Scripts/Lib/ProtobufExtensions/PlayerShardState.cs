namespace BitCraft.Global
{
    public partial class PlayerShardState
    {
        public static PlayerShardState Get(ulong EntityId)
        {
            return SpacetimeService.global.Db.PlayerShardState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out PlayerShardState result)
        {
            result = SpacetimeService.global.Db.PlayerShardState.EntityId.Find(EntityId);
            return result != null;
        }
    }
}