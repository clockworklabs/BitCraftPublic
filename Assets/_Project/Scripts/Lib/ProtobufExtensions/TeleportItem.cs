using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class TeleportItemDesc
    {
        public static TeleportItemDesc Get(int id)
        {
            return SpacetimeService.conn.Db.TeleportItemDesc.Id.Find(id);
        }

        public static bool TryGet(int id, out TeleportItemDesc teleport)
        {
            teleport = Get(id);

            return teleport != null;
        }
    }
}
