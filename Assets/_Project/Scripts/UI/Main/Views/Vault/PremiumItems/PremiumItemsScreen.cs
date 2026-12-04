using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class VaultModal
    {
        public partial class PremiumItemsScreen : RishElement<NoProps, PremiumItemsScreenState>
        {
            protected override Element Render() => ComplexContainer.Create(
                className: new ClassName
                {
                    "ml-n2",
                    "p-3",
                    "flex-grow-1"
                },
                content: VStack.Create(
                    className: "flex-grow-1",
                    gap: 2,
                    children: new Children
                    {
                        SearchAndSortBar.Create(
                            searchTextChangedAction: SetSearchText,
                            sortTypeChangedAction: SetSortType),
                        FlexibleRTL.Create(
                            className: "tint-sand--5",
                            customColor: true),
                        PremiumItems.Create(searchText: State.searchText, sortType: State.sortType)
                    }),
                borderDetails: RTLDetails.VerySimple());

            private void SetSearchText(string value) => SetSearchText((RishString)value);
        }

        [RishValueType]
        public struct PremiumItemsScreenState
        {
            public RishString searchText;
            public SortType? sortType;
        }
    }
}