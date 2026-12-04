using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        public partial class ContributionsPlayers : RishElement<ContributionsPlayersProps, ContributionsPlayersState>
        {
            protected override Element Render() => EmpireStack.Create(
                title: "Player Contributions",
                icon: BasicIcons.User,
                backAction: GoBack,
                searchFilter: State.filter,
                onSearchFilter: SetFilter,
                content: ContributionsPlayersTable.Create(paginated: true, filter: State.filter));

            private void SetFilter(string v) => SetFilter((RishString)v);

            private void GoBack() => Props.backAction?.Invoke();
        }

        [RishValueType]
        public struct ContributionsPlayersProps
        {
            [IgnoreComparison]
            public Action backAction;
        }

        [RishValueType]
        public struct ContributionsPlayersState
        {
            public RishString filter;
        }
    }
}