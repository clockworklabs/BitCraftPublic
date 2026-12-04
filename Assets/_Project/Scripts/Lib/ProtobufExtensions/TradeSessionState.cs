namespace BitCraft.Spacetime
{
    public partial class TradeSessionState
    {
        public static TradeSessionState Get(ulong entityId) => SpacetimeService.conn.Db.TradeSessionState.EntityId.Find(entityId);

        public static bool TryGet(ulong entityId, out TradeSessionState result)
        {
            result = Get(entityId);
            return result != null;
        }
    }
}