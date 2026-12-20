using System.Collections.Generic;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private sealed partial class InteractionIndex
        {
            private IEnumerable<object> AddEmpireSupplyPanels()
            {
                var db = connection.Db;
                foreach (var supply in db.EmpireSuppliesDesc.Iter())
                {
                    yield return null;
                    Add("Supply an empire", One(Cargo(supply.CargoId)), order: 45);
                }
            }
        }
    }
}