using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class BuildingRepairsDesc
    {
        public static IEnumerable<BuildingRepairsDesc> Enumerator
        {
            get
            {
                return SpacetimeService.conn.Db.BuildingRepairsDesc.Iter();
            }
        }

        public int PrimaryKey => CargoId;

        public static BuildingRepairsDesc Get(int index)
        {
            return SpacetimeService.conn.Db.BuildingRepairsDesc.CargoId.Find(index);
        }

        public static bool TryGet(int id, out BuildingRepairsDesc value)
        {
            value = Get(id);
            return value != null;
        }

        public static List<int> AllIds()
        {
            var ids = new List<int>();
            foreach (var buildingRepairs in SpacetimeService.conn.Db.BuildingRepairsDesc.Iter())
            {
                ids.Add(buildingRepairs.CargoId);
            }
            return ids;
        }
    }
}
