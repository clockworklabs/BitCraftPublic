namespace BitCraft.Global
{
    public partial class ChatChannelState
    {
        public static ChatChannelState Get(ulong entityId) => SpacetimeService.global.Db.ChatChannelState.EntityId.Find(entityId);
        public static bool TryGet(ulong entityId, out ChatChannelState result)
        {
            result = Get(entityId);
            return result != null;
        }
    }
}