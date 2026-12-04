using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class InteriorNetworkDesc
    {
        public static InteriorNetworkDesc Get(int buildingId)
        {
            return SpacetimeService.conn.Db.InteriorNetworkDesc.BuildingId.Find(buildingId);
        }

        public static InteriorNetworkDesc GetFromInteriorInstanceId(int interiorInstanceId)
        {
            foreach (var id in SpacetimeService.conn.Db.InteriorNetworkDesc.Iter())
            {
                if (id.ChildInteriorInstances.Contains(interiorInstanceId))
                {
                    return id;
                }
            }
            return null;
        }
    }
}
