using System.Collections.Generic;

namespace BitCraft.Spacetime
{
    public partial class ProspectingDesc
    {
        public static IEnumerable<ProspectingDesc> Enumerator => SpacetimeService.conn.Db.ProspectingDesc.Iter();

        public static ProspectingDesc Get(int id) => SpacetimeService.conn.Db.ProspectingDesc.Id.Find(id);
        public static bool TryGet(int id, out ProspectingDesc value)
        {
            value = Get(id);
            return value != null;
        }
    }
}