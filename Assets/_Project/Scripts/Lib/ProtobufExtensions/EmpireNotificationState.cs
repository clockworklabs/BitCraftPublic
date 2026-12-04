using BitCraft.Internationalization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace BitCraft.Global
{
    public partial class EmpireNotificationState
    {
        public static EmpireNotificationState Get(ulong entityId) => SpacetimeService.global.Db.EmpireNotificationState.EntityId.Find(entityId);
        public static bool TryGet(ulong entityId, out EmpireNotificationState result)
        {
            result = Get(entityId);
            return result != null;
        }

        public static string GetText(EmpireNotificationType type, List<string> replacementText)
        {
            var desc = SpacetimeService.conn.Db.EmpireNotificationDesc.Iter().FirstOrDefault(end => (int)end.NotificationType == (int)type);
            var text = desc.Text;
            StringBuilder sb = new StringBuilder(text.Length * 2);
            sb.Append(text);
            foreach (var r in replacementText)
            {
                sb.Append(I18N.TEMPLATE_SEPARATOR);
                sb.Append(r);
            }
            return sb.ToString();
        }
    }
}