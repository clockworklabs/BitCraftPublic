namespace BitCraft.Spacetime
{
    public partial class NpcState
    {
        public static NpcState Get(ulong EntityId)
        {
            return SpacetimeService.conn.Db.NpcState.EntityId.Find(EntityId);
        }


        public static bool TryGet(ulong EntityId, out NpcState result)
        {
            result = SpacetimeService.conn.Db.NpcState.EntityId.Find(EntityId);
            return result != null;
        }

        public int TimeRemainingUntilNextAction => (int)((ulong)(NextActionTimestamp.MicrosecondsSinceUnixEpoch / 1000000) - (ulong)System.DateTimeOffset.Now.ToUnixTimeSeconds());

        public NpcDesc Description => NpcDesc.Get(NpcType);

        public string Name => Description?.Name;
    }
}