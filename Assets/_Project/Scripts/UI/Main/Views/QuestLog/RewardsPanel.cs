using System;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class QuestLogModal
    {
        public partial class RewardsPanel : RishElement<RewardsProps>
        {
            protected override Element Render()
            {
                var questDesc = SpacetimeService.conn.Db.QuestChainDesc.Id.Find(Props.selectedQuestId);
                if (questDesc == null)
                {
                    return Element.Null;
                }

                var buttonProps = CreateRewardButton();

                return ComplexContainer.Create(
                    borderDetails: RTLDetails.Balanced(),
                    renderContentOverBorder: true,
                    content: HStack.Create(
                        className: new ClassName
                        {
                            "justify-content-between",
                            "align-items-center",
                            "pl-6",
                            "pt-6",
                            "pb-6"
                        },
                        children: new Children
                        {
                            VStack.Create(
                                gap: 3,
                                children: new Children
                                {
                                    H5.Create(text:"Rewards", className: "text-gold"),
                                    questDesc.Rewards.Count > 0 ?
                                        RewardEntities.Create(rewards: questDesc.Rewards)
                                        : P.Create(text: "None")
                                }),
                            buttonProps != null ? RightLargeButton.Create(props: buttonProps.Value) : Element.Null
                        }
                    ));
            }

            private LargeButtonProps? CreateRewardButton()
            {
                return Props.questState switch
                {
                    QuestStatus.Locked => null,
                    QuestStatus.NotStarted => new LargeButtonProps
                    {
                        icon = BasicIcons.Star,
                        label = "Start",
                        action = StartQuest,
                        soundType = ButtonType.QuestStart
                    },
                    QuestStatus.Untracked => new LargeButtonProps
                    {
                        icon = BasicIcons.Star,
                        label = "Track",
                        action = TrackQuest,
                        soundType = ButtonType.QuestStart
                    },
                    QuestStatus.Tracked => new LargeButtonProps
                    {
                        icon = BasicIcons.Cross,
                        label = "Untrack",
                        action = UntrackQuest,
                        soundType = ButtonType.QuestAbandon
                    },
                    QuestStatus.TurnIn => new LargeButtonProps
                    {
                        icon = BasicIcons.Check,
                        label = "Turn In",
                        action = TurnInQuest,
                        soundType = ButtonType.QuestReward
                    },
                    QuestStatus.Completed => null,
                    _ => null
                };
            }

            private void StartQuest()
            {
                SpacetimeService.conn.Reducers.StartQuestChain(Props.selectedQuestId);
                UIState.Close(ModalType.QuestLog);
            }

            private void TrackQuest()
            {
                SpacetimeService.conn.Reducers.SetQuestTracked(Props.selectedQuestId, true);
            }

            private void UntrackQuest()
            {
                SpacetimeService.conn.Reducers.SetQuestTracked(Props.selectedQuestId, false);
            }

            private void TurnInQuest()
            {
                SpacetimeService.conn.Reducers.CompleteQuestChain(Props.selectedQuestId);
            }
        }

        [RishValueType]
        public struct RewardsProps
        {
            public int selectedQuestId;
            public QuestStatus questState;
        }
    }
}