using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        public enum ContributionsNavigation { Summary, Log, TopSettlements, TopPlayers }

        private partial class ContributionsScreen : RishElement<ContributionsScreenProps, ContributionsScreenState>
        {
            protected override Element Render() => State.navigation switch
            {
                ContributionsNavigation.Log => ContributionsLog.Create(backAction: NavigateToSummary),
                ContributionsNavigation.TopSettlements => ContributionsSettlements.Create(backAction: NavigateToSummary),
                ContributionsNavigation.TopPlayers => ContributionsPlayers.Create(backAction: NavigateToSummary),
                _ => EmpireScreen.Create(tab: Tab.Contributions, content: ContributionsSummary.Create(inspectAllLogsAction: NavigateToLog, inspectTopSettlementsAction: NavigateToTopSettlements, inspectTopPlayersAction: NavigateToTopPlayers))
            };

            private void NavigateToSummary() => SetNavigation(ContributionsNavigation.Summary);
            private void NavigateToLog() => SetNavigation(ContributionsNavigation.Log);
            private void NavigateToTopSettlements() => SetNavigation(ContributionsNavigation.TopSettlements);
            private void NavigateToTopPlayers() => SetNavigation(ContributionsNavigation.TopPlayers);
        }

        [RishValueType]
        public struct ContributionsScreenProps
        {
            public ulong entityId;
        }

        [RishValueType]
        public struct ContributionsScreenState
        {
            public ContributionsNavigation navigation;
        }
    }
}