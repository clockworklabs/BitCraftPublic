using System.Linq;
using BitCraft.Onboarding.New;
using UnityEngine;

namespace BitCraft.Spacetime
{
    public partial class QuestChainState
    {
        public bool ReadyForTurnIn()
        {
            return StageId == -1 && !Completed;
        }

        public static (int complete, int totalQuests) CountQuestsComplete(int questDescId)
        {
            if (!QuestChainManager.Registry.QuestChains.TryGetValue(questDescId, out var questChain))
            {
                Debug.LogError($"QuestChainDesc ID {questDescId} isn't in the registry.");
                return (0, 1);
            }
            var questStageIds = questChain.GetQuestStageIds();

            var questChainState = SpacetimeService.conn.Db.QuestChainState.PlayerEntityId
                .Filter(Player.LocalEntityId)
                .FirstOrDefault(qcs => qcs.QuestChainDescId == questDescId);

            if (questChainState == null)
            {
                return (0, questStageIds.Count);
            }

            if (questChainState.Completed || questChainState.ReadyForTurnIn())
            {
                return (questStageIds.Count, questStageIds.Count);
            }

            var complete = questStageIds.IndexOf(questChainState.StageId);
            return (Mathf.Max(0, complete), questStageIds.Count);
        }

        public static QuestChainState GetLocalFirstTrackedQuest()
        {
            return SpacetimeService.conn.Db.QuestChainState.PlayerEntityId
                .Filter(Player.LocalEntityId)
                .FirstOrDefault(qcs => qcs.Tracked && !qcs.Completed);
        }
    }
}