using System.Collections.Generic;
using System.Linq;
using System.Text;
using BitCraft.UI.Randy;

namespace BitCraft.Spacetime
{

    public partial class EmpireNotificationDesc
    {
        public static IEnumerable<EmpireNotificationDesc> Enumerator => SpacetimeService.conn.Db.EmpireNotificationDesc.Iter();

        public static EmpireNotificationDesc Get(int id) => SpacetimeService.conn.Db.EmpireNotificationDesc.Id.Find(id);
        public static bool TryGet(int id, out EmpireNotificationDesc desc)
        {
            desc = Get(id);
            return desc != null;
        }
        
        public static EmpireNotificationDesc FilterByType(EmpireNotificationType type)
        {
            return SpacetimeService.conn.Db.EmpireNotificationDesc.Id.Find((int)type);
        }
    }

}