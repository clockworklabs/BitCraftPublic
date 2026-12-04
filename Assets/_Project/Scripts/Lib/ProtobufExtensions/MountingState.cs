

using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class MountingState
    {
        public static MountingState Get(ulong EntityId)
        {
            return SpacetimeService.conn.Db.MountingState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out MountingState result)
        {
            result = SpacetimeService.conn.Db.MountingState.EntityId.Find(EntityId);
            return result != null;
        }

        public IEnumerator<KeyValuePair<ulong, MountingState>> GetEnumerator() => SpacetimeService.conn.Db.MountingState.Iter().ToDictionary(item => item.EntityId).GetEnumerator();
    }
}


