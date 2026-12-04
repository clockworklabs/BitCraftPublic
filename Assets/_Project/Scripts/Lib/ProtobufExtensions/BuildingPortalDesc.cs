using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class BuildingPortalDesc
    {
        public static List<BuildingPortalDesc> GetByBuildingId(int buildingId)
        {
            return SpacetimeService.conn.Db.BuildingPortalDesc.BuildingId.Filter(buildingId).ToList();
        }
        public static IEnumerable<BuildingPortalDesc> Enumerator => SpacetimeService.conn.Db.BuildingPortalDesc.Iter();

        public int PrimaryKey => Id;

        public static BuildingPortalDesc Get(int id) => SpacetimeService.conn.Db.BuildingPortalDesc.Id.Find(id);
        public static bool TryGet(int id, out BuildingPortalDesc desc)
        {
            desc = Get(id);
            return desc != null;
        }

    }

}