using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class WeaponTypeDesc
    {
        public static IEnumerable<WeaponTypeDesc> Enumerator
        {
            get
            {
                return SpacetimeService.conn.Db.WeaponTypeDesc.Iter();
            }
        }

        public int PrimaryKey => Id;

        public static WeaponTypeDesc Get(int id)
        {
            return SpacetimeService.conn.Db.WeaponTypeDesc.Id.Find(id);
        }

        public static bool TryGet(int id, out WeaponTypeDesc result)
        {
            result = Get(id);
            return result != null;
        }
    }
}
