using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class BuildingTypeDesc
    {
        // Keep in sync with BuildingType.csv
        public static int Storage => 3;
        // Keep in sync with BuildingType.csv
        public static int Stockpile => 4;

        public static IEnumerable<BuildingTypeDesc> Enumerator
        {
            get
            {
                return SpacetimeService.conn.Db.BuildingTypeDesc.Iter();
            }
        }

        public int PrimaryKey => Id;

        public static BuildingTypeDesc Get(int id)
        {
            return SpacetimeService.conn.Db.BuildingTypeDesc.Id.Find(id);
        }
    }
}
