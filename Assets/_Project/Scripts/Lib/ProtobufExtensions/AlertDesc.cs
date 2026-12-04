using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class AlertDesc
    {
        public static IEnumerable<AlertDesc> Enumerator => SpacetimeService.conn.Db.AlertDesc.Iter();

        // TODO: Why isn't there a filterByEnum on the c# SDK?
        public static AlertDesc Get(AlertType type) => Enumerator.FirstOrDefault(a => a.AlertType == (int)type);
        public static bool TryGet(AlertType type, out AlertDesc value)
        {
            value = Get(type);
            return value != null;
        }

    }
}