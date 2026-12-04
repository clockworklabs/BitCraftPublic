using System.Collections.Generic;
using System.Linq;
using System.Text;
using BitCraft.UI.Randy;
using UnityEngine;

namespace BitCraft.Spacetime
{
    public partial class EmpireIconDesc
    {
        public static IEnumerable<EmpireIconDesc> Enumerator => SpacetimeService.conn.Db.EmpireIconDesc.Iter();

        public static EmpireIconDesc Get(int id) => SpacetimeService.conn.Db.EmpireIconDesc.Id.Find(id);
        public static bool TryGet(int id, out EmpireIconDesc desc)
        {
            desc = Get(id);
            return desc != null;
        }
    }
}