using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class QuestLogModal
    {
        public partial class QuestList : RishElement<QuestListProps>
        {
            protected override Element Render()
            {
                var scrollContent = new Children();

                var turnIn = new Children();
                var started = new Children();
                var notStarted = new Children();
                var locked = new Children();
                var completed = new Children();

                foreach (var questData in Props.questData.OrderByDescending(data =>
                             data.IsRecommended && (data.State is QuestStatus.NotStarted
                                 or QuestStatus.Untracked or QuestStatus.Tracked)))
                {
                    var item = QuestListItem.Create(
                        key: (ulong)questData.Id,
                        questData: questData,
                        selected: questData.Id == Props.selectedQuestId,
                        onItemSelected: Sappy.OnQuestSelected);

                    switch (questData.State)
                    {
                        case QuestStatus.Locked:
                            locked.Add(item);
                            break;
                        case QuestStatus.NotStarted:
                            notStarted.Add(item);
                            break;
                        case QuestStatus.Untracked:
                            started.Add(item);
                            break;
                        case QuestStatus.Tracked:
                            var qcs = SpacetimeService.conn.Db.QuestChainState.PlayerEntityId
                                .Filter(Player.LocalEntityId)
                                .First(qcs => qcs.QuestChainDescId == questData.Id);
                            if (qcs.ReadyForTurnIn())
                            {
                                turnIn.Add(item);
                            }
                            else
                            {
                                started.Add(item);
                            }
                            break;
                        case QuestStatus.TurnIn:
                            turnIn.Add(item);
                            break;
                        case QuestStatus.Completed:
                            completed.Add(item);
                            break;
                        default:
                            throw new ArgumentOutOfRangeException();
                    }
                }

                if (turnIn.Count > 0)
                {
                    var questStack = VStack.Create(gap: 1, children: turnIn);
                    scrollContent.Add(VStack.Create(gap: 2, children: new Children
                    {
                        H5.Create(text: "Turn In", className: "text-gold"),
                        questStack
                    }));
                }

                if (started.Count > 0)
                {
                    var questStack = VStack.Create(gap: 1, children: started);
                    scrollContent.Add(VStack.Create(gap: 2, children: new Children
                    {
                        H5.Create(text: "Started", className: "text-gold"),
                        questStack
                    }));
                }

                if (notStarted.Count > 0)
                {
                    var questStack = VStack.Create(gap: 1, children: notStarted);
                    scrollContent.Add(VStack.Create(gap: 2, children: new Children
                    {
                        H5.Create(text: "Not Started", className: "text-gold"),
                        questStack
                    }));
                }

                if (locked.Count > 0)
                {
                    scrollContent.Add(VStack.Create(gap: 1, children: locked));
                }

                if (completed.Count > 0)
                {
                    scrollContent.Add(VStack.Create(gap: 1, children: completed));
                }

                return VScrollView.Create(
                    key: (ulong)Props.tab,
                    className: "flex-grow-1",
                    gap: 3,
                    children: scrollContent);
            }

            [SapTarget]
            private void OnQuestSelected(int questId)
            {
                Props.onQuestSelected?.Invoke(questId);
            }
        }

        [RishValueType]
        public struct QuestListProps
        {
            public Tabs tab;
            public RishList<QuestData> questData;
            public int selectedQuestId;

            [IgnoreComparison]
            public Action<int> onQuestSelected;
        }
    }
}