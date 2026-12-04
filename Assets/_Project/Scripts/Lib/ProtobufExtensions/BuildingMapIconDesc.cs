using System.Collections.Generic;

namespace BitCraft.Spacetime
{
    public partial class BuildingMapIconDesc
    {
        public static IEnumerable<BuildingMapIconDesc> Enumerator => SpacetimeService.conn.Db.BuildingMapIconDesc.Iter();

        public static BuildingMapIconDesc Get(int buildingId)
        {
            return SpacetimeService.conn.Db.BuildingMapIconDesc.BuildingId.Find(buildingId);
        }

        public static bool TryGet(int buildingId, out BuildingMapIconDesc result)
        {
            result = Get(buildingId);
            return result != null;
        }
    }
}