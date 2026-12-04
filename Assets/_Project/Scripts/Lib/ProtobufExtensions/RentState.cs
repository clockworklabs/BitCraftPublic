using System.Collections.Generic;

namespace BitCraft.Spacetime
{
    public partial class RentState
    {
        public static IEnumerable<RentState> Enumerator => SpacetimeService.conn.Db.RentState.Iter();

        public static RentState Get(ulong entityId) => SpacetimeService.conn.Db.RentState.EntityId.Find(entityId);
        public static bool TryGet(ulong entityId, out RentState result)
        {
            result = Get(entityId);
            return result != null;
        }
    }
}