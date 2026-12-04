using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class BuildingClaimDesc
    {
        public static IEnumerable<BuildingClaimDesc> Enumerator
        {
            get
            {
                return SpacetimeService.conn.Db.BuildingClaimDesc.Iter();
            }
        }

        public static BuildingClaimDesc Get(int buildingId)
        {
            return SpacetimeService.conn.Db.BuildingClaimDesc.BuildingId.Find(buildingId);
        }
    }
}
