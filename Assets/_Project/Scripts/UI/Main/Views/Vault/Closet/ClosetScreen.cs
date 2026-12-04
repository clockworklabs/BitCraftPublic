using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class VaultModal
    {
        private partial class ClosetScreen : RishElement<NoProps, ClosetScreenState>
        {
            protected override Element Render()
            {
                var filterTiles = new Children();

                foreach (var filterableType in Appearances.FilterableTypes)
                {
                    if (filterableType == CollectibleType.Crown)
                    {
                        var isEmperor = SpacetimeService.global.Db.EmpirePlayerDataState.EntityId.Find(Player.LocalEntityId)?.Rank == 0;
                        if (!isEmperor)
                        {
                            continue;
                        }
                    }

                    filterTiles.Add(FilterTile.Create(
                                        icon: filterableType.GetIcon(),
                                        selected: State.filterType.HasValue && State.filterType.Value == filterableType,
                                        index: filterTiles.Count,
                                        tooltipText: filterableType.GetText(),
                                        clickAction: OnFilterTileClicked));
                }

                return ComplexContainer.Create(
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
                            HStack.Create(
                                className: "flex-wrap",
                                gap: 1,
                                children: filterTiles),
                            FlexibleRTL.Create(
                                className: "tint-sand--5",
                                customColor: true),
                            Appearances.Create(
                                searchText: State.searchText,
                                sortType: State.sortType,
                                filterType: State.filterType)
                        }),
                    borderDetails: RTLDetails.VerySimple());
            }

            private void OnFilterTileClicked(int index)
            {
                var collectibleType = Appearances.FilterableTypes[index];

                if (State.filterType == collectibleType)
                {
                    SetFilterType(null);
                    return;
                }

                SetFilterType(collectibleType);
            }

            private void SetSearchText(string v) => SetSearchText((RishString)v);
        }

        [RishValueType]
        public struct ClosetScreenState
        {
            public RishString searchText;
            public SortType? sortType;
            public CollectibleType? filterType;
        }
    }
}