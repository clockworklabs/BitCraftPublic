using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private sealed partial class InteractionIndex
        {
            private IEnumerable<object> AddBuildingBuffPanels()
            {
                var db = connection.Db;
                foreach (var buff in db.BuildingBuffDesc.Iter())
                {
                    yield return null;
                    Add("Activate a buff", One(Building(buff.BuildingId)),
                        restrictions: buff.EmpireCurrencyCost > 0 ? new[] { $"{{0}} empire currency|~{buff.EmpireCurrencyCost}" } : null,
                        label: buff.Buffs.Select(effect => db.BuffDesc.Id.Find(effect.BuffId)?.Description).FirstOrDefault(name => name != null), order: 35);
                }
            }
        }
    }
}