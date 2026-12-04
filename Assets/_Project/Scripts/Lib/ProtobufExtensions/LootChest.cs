using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace BitCraft.Spacetime
{
    public partial class LootChestDesc
    {
        public static LootChestDesc Get(int cargoId)
        {
            return SpacetimeService.conn.Db.LootChestDesc.Id.Find(cargoId);
        }
    }
}
