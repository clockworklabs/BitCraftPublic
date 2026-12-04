using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        public partial class ContributionsSettlements : RishElement<ContributionsSettlementsProps, ContributionsSettlementsState>
        {
            protected override Element Render() => EmpireStack.Create(
                title: "Settlement Contributions",
                icon: BasicIcons.Claim,
                backAction: GoBack,
                searchFilter: State.filter,
                onSearchFilter: SetFilter,
                content: ContributionsSettlementsTable.Create(paginated: true, filter: State.filter));

            private void SetFilter(string v) => SetFilter((RishString)v);

            private void GoBack() => Props.backAction?.Invoke();
        }

        [RishValueType]
        public struct ContributionsSettlementsProps
        {
            [IgnoreComparison]
            public Action backAction;
        }

        [RishValueType]
        public struct ContributionsSettlementsState
        {
            public RishString filter;
        }
    }
}