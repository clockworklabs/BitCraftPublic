using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class WeaponDesc
    {
        public static IEnumerable<WeaponDesc> Enumerator
        {
            get
            {
                return SpacetimeService.conn.Db.WeaponDesc.Iter();
            }
        }

        public int PrimaryKey => ItemId;

        public static WeaponDesc Get(int id)
        {
            return SpacetimeService.conn.Db.WeaponDesc.ItemId.Find(id);
        }

        public static bool TryGet(int id, out WeaponDesc weapon)
        {
            weapon = Get(id);

            return weapon != null;
        }

        public static bool IsWeapon(int itemId)
        {
            var weapon = Get(itemId);
            return weapon != null;
        }
    }
}
