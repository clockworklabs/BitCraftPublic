using System;
using System.Linq;
using BitCraft.Onboarding.New;
using RishUI;
using Roots;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class QuestLogModal
    {
        public partial class QuestListPanel : RishElement<QuestListPanelProps, QuestListPanelState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                SetTabIndex((int)Props.tab);
                SetSelectedQuestId(Props.selectedQuestId);

                if (Props.questData.All(qd => qd.Id != Props.selectedQuestId))
                {
                    Props.onQuestSelected?.Invoke(0);
                }
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                return VStack.Create(
                    className: "questlog-questlist",
                    gap: 3,
                    children: new Children
                    {
                        SmallTabsNavigator.Create(
                            className: "flex-grow-1",
                            gap: 3,
                            index: State.tabIndex,
                            onNavigation: Sappy.OnTabSelected,
                            tabs: new RishList<SmallTab>
                            {
                                new() { icon = BasicIcons.Menu, content = QuestList.Create(key: (ulong)Tabs.Available, tab: Tabs.Available, questData: Props.questData, selectedQuestId: Props.selectedQuestId, onQuestSelected: Props.onQuestSelected) },
                                new() { icon = BasicIcons.Lock, content = QuestList.Create(key: (ulong)Tabs.Locked, tab: Tabs.Locked, questData: Props.questData, selectedQuestId: Props.selectedQuestId, onQuestSelected: Props.onQuestSelected) },
                                new() { icon = BasicIcons.Check, content = QuestList.Create(key: (ulong)Tabs.Completed, tab: Tabs.Completed, questData: Props.questData, selectedQuestId: Props.selectedQuestId, onQuestSelected: Props.onQuestSelected) }
                            })
                    });
            }

            [SapTarget]
            private void OnTabSelected(int tab)
            {
                SetSelectedQuestId(0);
                SetTabIndex(tab);
                Props.onTabSelected?.Invoke((Tabs)tab);
            }
        }

        [RishValueType]
        public struct QuestListPanelProps
        {
            public Tabs tab;
            public RishList<QuestData> questData;
            public int selectedQuestId;

            [IgnoreComparison]
            public Action<int> onQuestSelected;

            [IgnoreComparison]
            public Action<Tabs> onTabSelected;
        }

        [RishValueType]
        public struct QuestListPanelState
        {
            public int tabIndex;
            public int selectedQuestId;
        }
    }
}