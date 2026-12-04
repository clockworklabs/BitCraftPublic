using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class EnvironmentDebuffDesc
    {
        public static IEnumerable<EnvironmentDebuffDesc> Enumerator
        {
            get
            {
                return SpacetimeService.conn.Db.EnvironmentDebuffDesc.Iter();
            }
        }

        public int PrimaryKey => BuffId;

        public static EnvironmentDebuffDesc Get(int id)
        {
            return SpacetimeService.conn.Db.EnvironmentDebuffDesc.BuffId.Find(id);
        }
    }
}
