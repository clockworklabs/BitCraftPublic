using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class BiomeDesc
    {
        public static BiomeDesc Get(Biome biome)
        {
            return SpacetimeService.conn.Db.BiomeDesc.BiomeType.Find((byte)biome);
        }

    }
}
