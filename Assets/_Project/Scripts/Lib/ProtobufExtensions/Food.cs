using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class FoodDesc
    {
        public static IEnumerable<FoodDesc> Enumerator
        {
            get
            {
                return SpacetimeService.conn.Db.FoodDesc.Iter();
            }
        }

        public int PrimaryKey => ItemId;

        public static FoodDesc Get(int index)
        {
            return SpacetimeService.conn.Db.FoodDesc.ItemId.Find(index);
        }

        public static bool TryGet(int id, out FoodDesc food)
        {
            food = Get(id);

            return food != null;
        }
    }
}
