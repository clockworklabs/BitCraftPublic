using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private sealed partial class InteractionIndex
        {
            private IEnumerable<object> AddEmpireCrownPanels()
            {
                var db = connection.Db;
                foreach (var entry in db.EmpireTerritoryDesc.Iter().Where(entry => entry.CrownCollectibleId > 0))
                {
                    yield return null;
                    Add("Empire crown", outputs: One(Collectible(entry.CrownCollectibleId)), order: 25);
                }
            }
        }
    }
}