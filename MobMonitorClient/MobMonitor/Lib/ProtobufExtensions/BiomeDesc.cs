using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class BiomeDesc
    {
        public static BiomeDesc Get(Biome biome)
        {
            return SpacetimeRegionService.Conn.Db.BiomeDesc.BiomeType.Find((byte)biome);
        }

    }
}

