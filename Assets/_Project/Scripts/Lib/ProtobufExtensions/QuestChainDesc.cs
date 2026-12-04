using System.Linq;
using BitCraft.Onboarding.New;
using UnityEngine;

namespace BitCraft.Spacetime
{
    public enum QuestStatus { Locked, NotStarted, Untracked, Tracked, TurnIn, Completed, Hint }
    public partial class QuestChainDesc
    {
        public static bool TryGet(int id, out QuestChainDesc desc)
        {
            desc = Get(id);
            return desc != null;
        }

        public static QuestChainDesc Get(int id)
        {
            return SpacetimeService.conn.Db.QuestChainDesc.Id.Find(id);
        }

        public bool RequirementsMet()
        {
            if (!QuestChainManager.Registry.QuestChains.TryGetValue(Id, out var chain))
            {
                Debug.LogError($"QuestChainDesc ID {Id} isn't in the registry.");
                return false;
            }

            if (chain.requirements == null)
            {
                return true;
            }

            foreach (var requirement in chain.requirements)
            {
                if (!requirement.IsMet())
                {
                    return false;
                }
            }

            return true;
        }

        public QuestStatus GetStatus()
        {
            if (IsHint)
            {
                return QuestStatus.Hint;
            }

            var qcs = SpacetimeService.conn.Db.QuestChainState.PlayerEntityId
                .Filter(Player.LocalEntityId)
                .FirstOrDefault(qcs => qcs.QuestChainDescId == Id);

            var requirementsMet = RequirementsMet();
            if (qcs == null)
            {
                return requirementsMet ? QuestStatus.NotStarted : QuestStatus.Locked;
            }

            if (qcs.ReadyForTurnIn())
            {
                return QuestStatus.TurnIn;
            }

            if (qcs.Completed)
            {
                return QuestStatus.Completed;
            }

            return qcs.Tracked ? QuestStatus.Tracked : QuestStatus.Untracked;
        }
    }
}