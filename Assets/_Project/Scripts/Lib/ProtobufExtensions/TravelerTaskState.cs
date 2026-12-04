using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class TravelerTaskState
    {
        public static TravelerTaskState Get(ulong entityId) => SpacetimeService.conn.Db.TravelerTaskState.EntityId.Find(entityId);
        public static bool TryGet(ulong entityId, out TravelerTaskState result)
        {
            result = Get(entityId);
            return result != null;
        }

        public static float SecondsLeft()
        {
            var timer = SpacetimeService.conn.Db.TravelerTaskLoopTimer.Iter().FirstOrDefault();
            return timer?.ScheduledAt.SecondsLeft() ?? 0;
        }
    }
}