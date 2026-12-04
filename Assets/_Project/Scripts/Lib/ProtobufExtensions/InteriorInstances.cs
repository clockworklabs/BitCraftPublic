using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class InteriorInstanceDesc
    {
        public static InteriorInstanceDesc Get(int id)
        {
            return SpacetimeService.conn.Db.InteriorInstanceDesc.Id.Find(id);
        }

    }
}
