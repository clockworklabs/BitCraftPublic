using System.Collections.Generic;
using System.Linq;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private sealed partial class InteractionIndex
        {
            private IEnumerable<object> AddBuildingRestrictionsPanels()
            {
                var db = connection.Db;
                foreach (var biome in db.BiomeDesc.Iter().Where(biome => biome.DisallowPlayerBuild))
                {
                    yield return null;
                    Add("Building restrictions", One(BiomeLink(biome.BiomeType)), label: "Player construction is restricted here", order: 60);
                }
            }
        }
    }
}