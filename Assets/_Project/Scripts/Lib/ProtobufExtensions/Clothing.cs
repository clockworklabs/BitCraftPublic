using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class ClothingDesc
    {
        public static IEnumerable<ClothingDesc> Enumerator
        {
            get
            {
                return SpacetimeService.conn.Db.ClothingDesc.Iter();
            }
        }

        public int PrimaryKey => ItemId;

        public static ClothingDesc Get(int index)
        {
            return SpacetimeService.conn.Db.ClothingDesc.ItemId.Find(index);
        }
    }
}
