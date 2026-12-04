using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        public partial class ContributionsLog : RishElement<ContributionsLogProps, ContributionsLogState>
        {
            protected override Element Render() => EmpireStack.Create(
                title: "All Contributions",
                icon: BasicIcons.Menu,
                backAction: GoBack,
                searchFilter: State.filter,
                onSearchFilter: SetFilter,
                content: ContributionsLogTable.Create(paginated: true, filter: State.filter));

            private void SetFilter(string v) => SetFilter((RishString)v);

            private void GoBack() => Props.backAction?.Invoke();
        }

        [RishValueType]
        public struct ContributionsLogProps
        {
            [IgnoreComparison]
            public Action backAction;
        }

        [RishValueType]
        public struct ContributionsLogState
        {
            public RishString filter;
        }
    }
}