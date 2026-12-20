using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class ContributionsSummary : RishElement<ContributionsSummaryProps, ContributionsSummaryState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                ContributionsState.OnContributionsUpdate += SetupContributionsCount;
                ContributionsState.OnSettlementsUpdate += SetupSettlementsCount;
                ContributionsState.OnPlayersUpdate += SetupPlayersCount;

                SetupContributionsCount();
                SetupSettlementsCount();
                SetupPlayersCount();
            }
            void IMountingListener.ElementWillUnmount()
            {
                ContributionsState.OnContributionsUpdate -= SetupContributionsCount;
                ContributionsState.OnSettlementsUpdate -= SetupSettlementsCount;
                ContributionsState.OnPlayersUpdate -= SetupPlayersCount;
            }
            
            protected override Element Render()
            {
                return HStack.Create(
                    className: "flex-grow-1",
                    gap: 3,
                    children: new Children
                    {
                        SimpleContainer.Create(
                            className: new ClassName
                            {
                                "flex-basis-50",
                                "p-4"
                            },
                            content: VStack.Create(
                                className: "flex-grow-1",
                                gap: 4,
                                children: new Children
                                {
                                    HStack.Create(
                                        className: "align-items-center",
                                        gap: 3,
                                        children: new Children
                                        {
                                            Icon.Create(size: 3, symbol: BasicIcons.Menu),
                                            H4.Create(text: "Contribution Log")
                                        }),
                                    ContributionsLogTable.Create(),
                                    SmallButton.Create(type: SmallButton.Type.Secondary, label: "See All Log Entries", disabled: State.contributionsCount <= 0, action: InspectAllLogs)
                                })),
                        SimpleContainer.Create(
                            className: new ClassName
                            {
                                "flex-basis-50",
                                "p-4"
                            },
                            content: VStack.Create(
                                className: "flex-grow-1",
                                gap: 4,
                                children: new Children
                                {
                                    HStack.Create(
                                        className: "align-items-center",
                                        gap: 3,
                                        children: new Children
                                        {
                                            Icon.Create(size: 3, symbol: BasicIcons.User),
                                            H4.Create(text: "Top 15 Players"),
                                            P.Create(text: $"{{0}} Players|~{State.playersCount}")
                                        }),
                                    ContributionsPlayersTable.Create(),
                                    SmallButton.Create(type: SmallButton.Type.Secondary, label: "See All Players", action: InspectTopPlayers)
                                }))
                    });
            }

            private void InspectAllLogs() => Props.inspectAllLogsAction?.Invoke();
            private void InspectTopSettlements() => Props.inspectTopSettlementsAction?.Invoke();
            private void InspectTopPlayers() => Props.inspectTopPlayersAction?.Invoke();

            private void SetupContributionsCount() => SetContributionsCount(ContributionsState.GetContributionsCount());
            private void SetupSettlementsCount() => SetSettlementsCount(ContributionsState.GetSettlementsCount());
            private void SetupPlayersCount() => SetPlayersCount(ContributionsState.GetPlayersCount());
        }

        [RishValueType]
        public struct ContributionsSummaryProps
        {
            [IgnoreComparison]
            public Action inspectAllLogsAction;
            [IgnoreComparison]
            public Action inspectTopSettlementsAction;
            [IgnoreComparison]
            public Action inspectTopPlayersAction;
        }

        [RishValueType]
        public struct ContributionsSummaryState
        {
            public int contributionsCount;
            public int settlementsCount;
            public int playersCount;
        }
    }
}