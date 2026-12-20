using System.Linq;
using BitCraft.Onboarding.New;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class QuestLogModal
    {
        public partial class Info : RishElement<InfoProps>
        {
            protected override Element Render()
            {
                if (!QuestChainManager.Registry.QuestChains.TryGetValue(Props.selectedQuestId, out var questChain))
                {
                    return Element.Null;
                }

                // Requirements
                var requirementsChecklistEntries = new RishList<ChecklistEntry>();
                var requirementsMet = 0;
                var requiredQuestLinks = new Children();
                foreach (var requirement in questChain.requirements)
                {
                    requirementsChecklistEntries.Add(requirement.GetChecklistEntry(out var check));
                    requirementsMet += check ? 1 : 0;

                    if (requirement.type == QuestChainRequirement.Type.QuestChain)
                    {
                        requiredQuestLinks.Add(P.Create(text: $"(quest={{0}})|~{requirement.questChain.id}", parseHyperlinks: true));
                    }
                }

                // Unlocks
                // var unlocksChecklistEntries = new RishList<ChecklistEntry>();
                var unlockQuestsLinks = new Children();
                foreach (var questDesc in SpacetimeService.conn.Db.QuestChainDesc.Iter())
                {
                    if (questDesc.IsSecret || questDesc.IsHint || questDesc.Unstartable)
                    {
                        continue;
                    }

                    foreach (var req in questDesc.Requirements)
                    {
                        if (req is QuestRequirement.QuestChain qc && qc.QuestChain_ == Props.selectedQuestId)
                        {
                            // var completed = SpacetimeService.conn.Db.QuestChainState.PlayerEntityId
                            //     .Filter(Player.LocalEntityId)
                            //     .FirstOrDefault(qcs => qcs.QuestChainDescId == questDesc.Id)?.Completed ?? false;
                            // var label = $"(quest={questDesc.Id})";
                            // unlocksChecklistEntries.Add(new ChecklistEntry(completed, label));

                            unlockQuestsLinks.Add(P.Create(text: $"(quest={{0}})|~{questDesc.Id}", parseHyperlinks: true));
                            break;
                        }
                    }
                }

                // Tasks
                var tasksChecklistEntries = new RishList<ChecklistEntry>();
                var qcs = SpacetimeService.conn.Db.QuestChainState.PlayerEntityId.Filter(Player.LocalEntityId)
                    .FirstOrDefault(qcs => qcs.QuestChainDescId == Props.selectedQuestId);
                var currentQuestIndex = questChain.questStages.FindIndex(stage => stage.id == qcs?.StageId);
                var allTasksComplete = qcs != null && (qcs.Completed || qcs.ReadyForTurnIn());
                var totalTasks = 0;
                var completedTasks = 0;
                for (int i = 0; i < questChain.questStages.Count; i++)
                {
                    var stage = questChain.questStages[i];
                    if (stage.type != QuestStage.Type.Quest)
                    {
                        continue;
                    }

                    var complete = allTasksComplete || i < currentQuestIndex;
                    tasksChecklistEntries.Add(new ChecklistEntry(complete, stage.questShortDescription));
                    totalTasks++;
                    completedTasks += complete ? 1 : 0;
                }

                // Implicit Rewards
                var questChainDesc = QuestChainDesc.Get(Props.selectedQuestId);
                var implicitRewardsPanel = questChainDesc != null && questChainDesc.ImplicitRewards.Count > 0 ?
                    SimpleContainer.Create(
                        className: new ClassName { "p-3", "tint-white--10" },
                        content: VStack.Create(
                            gap: 3,
                            children: new Children
                            {
                                H6.Create(text: $"Obtained During Quest",
                                    className: "text-gold"),
                                RewardEntities.Create(rewards: questChainDesc.ImplicitRewards)
                            })
                        ) : Element.Null;
                // var implicitRewardsPanel = questChainDesc != null && questChainDesc.ImplicitRewards.Count > 0 ?
                //     RewardEntities.Create(questChainDesc.ImplicitRewards) : Element.Null;

                var requirements = VStack.Create(
                    gap: 3,
                    children: new Children
                    {
                        H6.Create(text: $"Requirements ({{0}}/{{1}})|~{requirementsMet}|~{questChain.requirements.Count}", className: "text-gold"),
                        Checklist.Create(entries: requirementsChecklistEntries)
                    });

                // var unlocks = VStack.Create(
                //     gap: 3,
                //     children: new Children
                //     {
                //         H6.Create(text: "Required By", className: "text-gold"),
                //         Checklist.Create(entries: unlocksChecklistEntries)
                //     });

                var tasks = VStack.Create(
                    gap: 3,
                    children: new Children
                    {
                        H6.Create(text: $"Tasks ({{0}}/{{1}})|~{completedTasks}|~{totalTasks}", className: "text-gold"),
                        Checklist.Create(entries: tasksChecklistEntries)
                    });

                var requirementsAndUnlocksBrowser = HStack.Create(
                    gap: 4,
                    children: new Children
                    {
                        requiredQuestLinks.Count <= 0 ? Element.Null :
                        VStack.Create(
                            gap: 2,
                            className: new ClassName {"text-left", "flex-grow-1"},
                            children: new Children
                            {
                                P.Create(text: "Required Quests", className: new ClassName{"text-azure", "themed"}),
                                requiredQuestLinks
                            }
                            ),
                        unlockQuestsLinks.Count <= 0 ? Element.Null :
                        VStack.Create(
                            gap: 2,
                            className: new ClassName {"text-right", "flex-grow-1"},
                            children: new Children
                            {
                                P.Create(text: "Unlocks Quests", className: new ClassName{"text-azure", "themed"}),
                                unlockQuestsLinks
                            }
                        )
                    }
                );

                return VScrollView.Create(
                    key: (ulong)Props.selectedQuestId,
                    gap: 3,
                    className: new ClassName { "mx-6", "flex-grow-1" }, // For some reason mx-6 makes the children actually respect the padding
                    children: new Children
                    {
                        requirementsAndUnlocksBrowser,
                        FlexibleRTL.Create(context: UIContext.Modal, className: "flex-grow-1"),
                        P.Create(
                            text: string.IsNullOrEmpty(questChain.description) ? questChain.shortDescription : questChain.description,
                            className: new ClassName{"text-azure", "alpha-70", "themed"},
                            enableRichText: true),
                        implicitRewardsPanel,
                        HStack.Create(
                            gap: 5,
                            children: new Children
                            {
                                //VStack.Create(gap: 4, children: new Children{requirements, unlocks}),
                                requirements,
                                FlexibleRTL.Create(vertical: true, className: "h-100"),
                                tasks
                            })
                    });
            }
        }

        [RishValueType]
        public struct InfoProps
        {
            public int selectedQuestId;
            public QuestStatus questState;
        }
    }
}