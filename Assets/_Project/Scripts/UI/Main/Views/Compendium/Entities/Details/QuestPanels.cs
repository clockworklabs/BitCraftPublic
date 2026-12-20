using System.Collections.Generic;
using System.Linq;
using BitCraft.Onboarding.New;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private sealed partial class InteractionIndex
        {
            private IEnumerable<object> AddQuestPanels()
            {
                var db = connection.Db;
                foreach (var quest in db.QuestChainDesc.Iter())
                {
                    yield return null;
                    if (quest.IsHint) continue;
                    var requirements = quest.Requirements.OfType<QuestRequirement.ItemStack>().Select(entry => entry.ItemStack_);
                    var levels = quest.Requirements.OfType<QuestRequirement.Level>().Select(entry => entry.Level_);
                    var rewards = quest.Rewards.OfType<QuestReward.ItemStack>().Select(entry => entry.ItemStack_);
                    Add("Quest reward", outputs: Outputs(rewards), requirements: Stacks(requirements), restrictions: Restrictions(levels),
                        label: quest.Name, visible: () => CanSeeQuest(quest.Id), order: 45);
                }

                foreach (var stage in db.QuestStageDesc.Iter())
                {
                    yield return null;
                    var inputs = stage.CompletionConditions.OfType<CompletionCondition.ItemStack>().Select(entry => entry.ItemStack_);
                    var requiredCollectibles = stage.CompletionConditions.OfType<CompletionCondition.Collectible>()
                        .Select(entry => Collectible(entry.Collectible_));
                    Add("Quest objective", Stacks(inputs.Where(entry => entry.IsConsumed).Select(entry => entry.ItemStack)),
                        requirements: Stacks(inputs.Where(entry => !entry.IsConsumed).Select(entry => entry.ItemStack)).Concat(requiredCollectibles),
                        label: db.QuestChainDesc.Id.Find(stage.ChainDescId)?.Name,
                        visible: () => CanSeeQuest(stage.ChainDescId), order: 50);
                }

                foreach (var reward in db.StageRewardsDesc.Iter())
                {
                    yield return null;
                    Add("Quest stage reward", outputs: Outputs(reward.Rewards),
                        label: db.QuestChainDesc.Id.Find(reward.ChainDescId)?.Name, visible: () => CanSeeQuest(reward.ChainDescId), order: 45);
                }
            }

            private IEnumerable<object> AddAuthoredQuestObjectives()
            {
                if (QuestChainManager.Instance == null) yield break;
                var quests = QuestChainManager.Registry?.QuestChains;
                if (quests == null) yield break;

                foreach (var quest in quests.Values.Where(quest => !quest.isHint))
                {
                    yield return null;
                    foreach (var stage in quest.questStages)
                    {
                        yield return null;
                        var events = stage.quest?.tasks?.Select(task => task.CompletionEvent) ?? Enumerable.Empty<OnboardingEvent>();
                        var actions = stage.actionSequence?.onboardingActions;
                        if (actions != null)
                            events = events.Concat(actions.OfType<WaitForEvent>().Select(action => action.Event));

                        var targets = events.SelectMany(QuestTargets).Where(target => target.IsValid).ToArray();
                        if (targets.Length == 0) continue;

                        var rewards = actions?.OfType<GrantStageReward>()
                            .Select(action => connection.Db.StageRewardsDesc.Id.Find(action.RewardId))
                            .Where(reward => reward != null)
                            .SelectMany(reward => Outputs(reward.Rewards));
                        Add("Quest objective", outputs: rewards, requirements: targets, label: quest.QuestChainName,
                            visible: () => CanSeeQuest(quest.id), order: 50);
                    }
                }
            }

            private static IEnumerable<RelatedEntity> QuestTargets(OnboardingEvent objective) => objective switch
            {
                OnEnemyAttacked attacked => One(Creature((int)attacked.Enemy)),
                OnBuildingConstructed constructed => One(Building(constructed.BuildingId)),
                OnBuildingNearby nearby => nearby.Buildings.Where(building => building != null).Select(building => Building(building.id)),
                OnResourceNearby nearby => One(Resource(nearby.ResourceId)),
                OnPlaceableNearby nearby => nearby.SelectedPlaceables().Select(placeable => Placeable(placeable.id)),
                _ => Enumerable.Empty<RelatedEntity>()
            };

            private bool CanSeeQuest(int id)
            {
                var quest = connection.Db.QuestChainDesc.Id.Find(id);
                return quest != null && (!quest.IsSecret || connection.Db.QuestChainState.PlayerEntityId
                    .Filter(Player.LocalEntityId).Any(state => state.QuestChainDescId == id));
            }
        }
    }
}