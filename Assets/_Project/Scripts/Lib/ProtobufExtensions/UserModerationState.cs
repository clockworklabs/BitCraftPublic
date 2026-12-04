namespace BitCraft.Global
{
    public partial class UserModerationState
    {
        public static UserModerationState Get(ulong entityId) => SpacetimeService.global.Db.UserModerationState.EntityId.Find(entityId);
        public static bool TryGet(ulong entityId, out UserModerationState result)
        {
            result = Get(entityId);
            return result != null;
        }
    }
}