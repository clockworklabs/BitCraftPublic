using System;
using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class AchievementsModal : RishElement<AchievementsModalProps, AchievementsModalState>, IPropsListener
    {
        public enum Tabs { Overview, Discoveries, Professions, Skills, Count }

        void IPropsListener.PropsDidChange()
        {
            Navigate(Props.externalTabIndex, Props.externalSkillId);
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render()
        {
            var tabs = new RishList<LargeTab>();
            for (int i = 0, n = (int)Tabs.Count; i < n; i++)
            {
                var tab = (Tabs)i;
                tabs.Add(new LargeTab
                {
                    title = GetTabTitle(tab),
                    content = tab switch
                    {
                        Tabs.Overview => AchievementsOverviewTab.Create(),
                        Tabs.Discoveries => AchievementsDiscoveriesTab.Create(),
                        Tabs.Professions => AchievementsProfessionsTab.Create(externalSkillId: State.externalSkillId),
                        Tabs.Skills => AchievementsSkillsTab.Create(externalSkillId: State.externalSkillId)
                    }
                });
            }

            return UniqueModal.Create(
                type: ModalType.Achievements,
                subtitle: GetTabLabel(State.Tab),
                size: Modal.Size.XXXL,
                content: Div.Create(
                    className: "flex-grow-1",
                    children: new Children {
                        LargeTabsNavigator.Create(
                            className: new ClassName
                            {
                                "flex-grow-1",
                                "ml-n4"
                            },
                            index: State.tabIndex,
                            tabs: tabs,
                            expandedTabs: true,
                            minTabsWidth: 566,
                            onNavigation: Sappy.Navigate),
                        TotalPoints.Create()
                    }));
        }

        [SapTarget]
        public void Navigate(int index)
        {
            SetTabIndex(index);
            SetExternalSkillId(0);
        }

        public void Navigate(int index, int professionTabIndex)
        {
            SetTabIndex(index);
            SetExternalSkillId(professionTabIndex);
        }

        private static string GetTabLabel(Tabs tab) => tab switch
        {
            Tabs.Overview => "Overview",
            Tabs.Discoveries => "Discoveries",
            Tabs.Professions => "Professions",
            Tabs.Skills => "Skills",
            _ => throw new ArgumentOutOfRangeException(nameof(tab), tab, null)
        };
        private static string GetTabIcon(Tabs tab) => tab switch
        {
            Tabs.Overview => SimplifiedIcons.Overview,
            Tabs.Discoveries => SimplifiedIcons.Resources,
            Tabs.Professions => SimplifiedIcons.Professions,
            Tabs.Skills => SimplifiedIcons.Professions,
            _ => throw new ArgumentOutOfRangeException(nameof(tab), tab, null)
        };
        private static LargeTabTitle GetTabTitle(Tabs tab) => tab switch
        {
            Tabs.Overview => new LargeTabTitle
            {
                icon = GetTabIcon(tab),
                label = GetTabLabel(tab)
            },
            Tabs.Discoveries => new LargeTabTitle
            {
                icon = GetTabIcon(tab),
                label = GetTabLabel(tab)
            },
            Tabs.Professions => new LargeTabTitle
            {
                icon = GetTabIcon(tab),
                label = GetTabLabel(tab)
            },
            Tabs.Skills => new LargeTabTitle
            {
                icon = GetTabIcon(tab),
                label = GetTabLabel(tab)
            },
            _ => throw new ArgumentOutOfRangeException(nameof(tab), tab, null)
        };
    }

    [RishValueType]
    public struct AchievementsModalProps
    {
        public int externalTabIndex;
        public int externalSkillId;
    }

    [RishValueType]
    public struct AchievementsModalState
    {
        public int tabIndex;
        public int externalSkillId;
        public int totalPoints;

        public AchievementsModal.Tabs Tab => (AchievementsModal.Tabs)tabIndex;
    }
}