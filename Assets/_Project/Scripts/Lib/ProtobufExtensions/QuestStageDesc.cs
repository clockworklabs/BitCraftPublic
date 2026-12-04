using System.Linq;
using BitCraft.Onboarding.New;
using UnityEngine;

namespace BitCraft.Spacetime
{
    public partial class QuestStageDesc
    {
        public static bool TryGet(int id, out QuestStageDesc desc)
        {
            desc = Get(id);
            return desc != null;
        }

        public static QuestStageDesc Get(int id)
        {
            return SpacetimeService.conn.Db.QuestStageDesc.Id.Find(id);
        }
    }
}