using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class CharacterModal
    {
        public partial class Content : RishElement<ContentProps, ContentState>
        {
            protected override Element Render()
            {
                var tabs = new RishList<SmallTab>();
                for (int i = 0, n = (int)Tabs.Count; i < n; i++)
                {
                    var tab = (Tabs)i;
                    tabs.Add(new SmallTab
                    {
                        title = GetTabName(tab),
                        content = tab switch
                        {
                            Tabs.Equipment => CharacterEquipmentTab.Create(entityId: Props.entityId),
                            Tabs.PrimaryProfessions => CharacterPrimaryProfessionsTab.Create(entityId: Props.entityId),
                            Tabs.SecondaryProfessions => CharacterSecondaryProfessionsTab.Create(entityId: Props.entityId),
                        }
                    });
                }

                return Div.Create(
                    className: "flex-grow-1",
                    children: new Children
                    {
                        VStack.Create(
                            className: "flex-grow-1",
                            gap: 3,
                            children: new Children
                            {
                                SmallTabsAutoNavigator.Create(
                                    className: "flex-grow-1",
                                    gap: 3,
                                    tabs: tabs),
                                SmallButton.Create(
                                    action: ShowStats,
                                    label: "View Detailed Statistics",
                                    type: SmallButton.Type.Secondary)
                            }),
                        State.showingStats
                            ? Div.Create(
                                className: "absolute-fill",
                                children: DetailedStatistics.Create(entityId: Props.entityId, backAction: HideStats))
                            : Element.Null
                    });
            }

            private void ShowStats() => SetShowingStats(true);
            private void HideStats() => SetShowingStats(false);
        }

        [RishValueType]
        public struct ContentProps
        {
            public ulong entityId;
        }

        [RishValueType]
        public struct ContentState
        {
            public bool showingStats;
        }

        public enum Tabs
        {
            Equipment,
            PrimaryProfessions,
            SecondaryProfessions,
            Count
        }

        private static string GetTabName(Tabs constructionTab) => constructionTab switch
        {
            Tabs.Equipment => "Equipment",
            Tabs.PrimaryProfessions => "Professions",
            Tabs.SecondaryProfessions => "Skills"
        };
    }
}