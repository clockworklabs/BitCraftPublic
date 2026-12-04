using System.Collections.Generic;

namespace BitCraft.Spacetime
{
    public partial class AlertState
    {
        public static IEnumerable<AlertState> Enumerator => SpacetimeService.conn.Db.AlertState.Iter();

        public static AlertState Get(ulong entityId) => SpacetimeService.conn.Db.AlertState.EntityId.Find(entityId);
        public static bool TryGet(ulong entityId, out AlertState result)
        {
            result = Get(entityId);
            return result != null;
        }
    }
}