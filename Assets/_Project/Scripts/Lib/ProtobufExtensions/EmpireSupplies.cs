using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class EmpireSuppliesDesc
    {
        public static IEnumerable<EmpireSuppliesDesc> Enumerator
        {
            get
            {
                return SpacetimeService.conn.Db.EmpireSuppliesDesc.Iter();
            }
        }

        public int PrimaryKey => CargoId;

        public static EmpireSuppliesDesc Get(int index)
        {
            return SpacetimeService.conn.Db.EmpireSuppliesDesc.CargoId.Find(index);
        }

        public static bool TryGet(int id, out EmpireSuppliesDesc value)
        {
            value = Get(id);
            return value != null;
        }

        public static List<int> AllIds()
        {
            var ids = new List<int>();
            foreach (var EmpireSupplies in Enumerator)
            {
                ids.Add(EmpireSupplies.CargoId);
            }
            return ids;
        }
    }
}
