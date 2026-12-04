using System;
using RishUI;
using Roots;


namespace BitCraft.UI.Randy
{
    public partial class VaultModal
    {
        private partial class SearchAndSortBar : RishElement<SearchAndSortBarProps, SearchAndSortBarState>
        {
            protected override Element Render()
            {
                var sortOptions = new RishList<DropdownOption>();

                for (var i = 0; i < (int)SortType.Count; i++)
                {
                    var vaultSortType = (SortType)i;

                    sortOptions.Add(vaultSortType.GetText());
                }

                return HStack.Create(
                    gap: 2,
                    children: new Children
                    {
                        TextInput.Create(
                            className: new ClassName
                            {
                                "flex-grow-1",
                                "flex-shrink-0"
                            },
                            value: State.searchText,
                            updateOnEveryKeystroke: true,
                            displayValue: "Search",
                            displayValueIsPlaceholder: true,
                            onChange: OnSearchTextChanged),
                        Div.Create(
                            className: "flex-grow-1",
                            children: Dropdown.Create(
                                placeholder: "Sort",
                                options: sortOptions,
                                index: State.sortType.HasValue ? (int)State.sortType.Value : -1,
                                action: OnSortDropdownChanged))
                    });
            }

            private void SetSearchText(string value)
            {
                SetSearchText((RishString)value);

                Props.searchTextChangedAction?.Invoke(value);
            }

            private void SetSortType(SortType? value)
            {
                RishSetSortType(value);

                Props.sortTypeChangedAction?.Invoke(value);
            }

            private void OnSearchTextChanged(string searchText) => SetSearchText(searchText);

            private void OnSortDropdownChanged(int index)
            {
                var sortType = (SortType)index;

                if (State.sortType == sortType)
                {
                    SetSortType(null);
                    return;
                }

                SetSortType(sortType);
            }
        }

        [RishValueType]
        public struct SearchAndSortBarProps
        {
            [IgnoreComparison]
            public Action<string> searchTextChangedAction;

            [IgnoreComparison]
            public Action<SortType?> sortTypeChangedAction;
        }

        [RishValueType]
        public struct SearchAndSortBarState
        {
            public RishString searchText;
            public SortType? sortType;
        }
    }
}