using System.Collections.Generic;
using System.Linq;
using System.Text;
using BitCraft.UI.Randy;
using UnityEngine;

namespace BitCraft.Spacetime
{
    public partial class EmpireColorDesc
    {
        public static IEnumerable<EmpireColorDesc> Enumerator => SpacetimeService.conn.Db.EmpireColorDesc.Iter();

        public static EmpireColorDesc Get(int id) => SpacetimeService.conn.Db.EmpireColorDesc.Id.Find(id);
        public static bool TryGet(int id, out EmpireColorDesc desc)
        {
            desc = Get(id);
            return desc != null;
        }

        public Color Color1 => ColorArgb.ToColorARGB();
        public Color Color2 => Color2Argb?.ToColorARGB() ?? Color.clear;
    }
}