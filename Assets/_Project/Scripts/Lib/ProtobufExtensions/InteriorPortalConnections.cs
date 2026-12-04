using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class InteriorPortalConnectionsDesc
    {
        public static InteriorPortalConnectionsDesc GetByEntrancePortalId(int portalId)
        {
            return SpacetimeService.conn.Db.InteriorPortalConnectionsDesc.EntrancePortalId.Filter(portalId).FirstOrDefault();
        }
    }
}
