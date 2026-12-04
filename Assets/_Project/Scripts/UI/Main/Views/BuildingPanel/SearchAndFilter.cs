using System;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class BuildingHUD
    {
        public partial class SearchAndFilter : RishElement<SearchAndFilterProps>
        {
            protected override Element Render()
            {
                var disabledFiltering = Props.tab == Tabs.Claim;
                var filtering = Props.filtering;

                return HStack.Create(
                    className: "align-items-center",
                    gap: 2,
                    children: new Children
                    {
                        Div.Create(
                            className: "flex-grow-1",
                            children: TextInput.Create(
                                disabled: disabledFiltering,
                                value: filtering.nameFilter,
                                updateOnEveryKeystroke: true,
                                onChange: SetNameFilter)),
                        Div.Create(
                            className: "building-dropdown",
                            children: Dropdown.Create(
                                disabled: disabledFiltering,
                                placeholder: "Tier",
                                index: filtering.tierFilter,
                                options: new RishList<DropdownOption>
                                {
                                    TierFormat.LongName(1),
                                    TierFormat.LongName(2),
                                    TierFormat.LongName(3),
                                    TierFormat.LongName(4),
                                    TierFormat.LongName(5),
                                    TierFormat.LongName(6)
                                },
                                action: SetTierFilter)),
                        Div.Create(
                            className: "building-dropdown",
                            children: Dropdown.Create(
                                disabled: disabledFiltering,
                                index: (int)filtering.sort,
                                options: new RishList<DropdownOption>
                                {
                                    "A-Z",
                                    "Tier"
                                },
                                action: SetSort)),
                        Div.Create(
                            className: "building-dropdown",
                            children: Dropdown.Create(
                                disabled: disabledFiltering,
                                index: (int)filtering.filter,
                                options: new RishList<DropdownOption>
                                {
                                    "No Filter",
                                    "Unacquired"
                                },
                                action: SetFilter))
                    });
            }

            private void SetNameFilter(string v)
            {
                var filtering = Props.filtering;
                filtering.nameFilter = v;
                OnFiltering(filtering);
            }

            private void SetTierFilter(int v)
            {
                var filtering = Props.filtering;
                filtering.tierFilter = v;
                OnFiltering(filtering);
            }

            private void SetSort(int v)
            {
                var filtering = Props.filtering;
                filtering.sort = (SortType)v;
                OnFiltering(filtering);
            }

            private void SetFilter(int v)
            {
                var filtering = Props.filtering;
                filtering.filter = (Filter)v;
                OnFiltering(filtering);
            }

            private void OnFiltering(BuildingFiltering filter) => Props.onFiltering?.Invoke(filter);
        }

        [RishValueType]
        public struct SearchAndFilterProps
        {
            public Tabs tab;
            public BuildingFiltering filtering;

            [IgnoreComparison]
            public Action<BuildingFiltering> onFiltering;
        }
    }
}