using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class InteriorShapeDesc
    {
        public static InteriorShapeDesc Get(int id)
        {
            return SpacetimeService.conn.Db.InteriorShapeDesc.Id.Find(id);
        }

        public int InteriorSize()
        {
            return Footprint.Count;
        }

    }
}
