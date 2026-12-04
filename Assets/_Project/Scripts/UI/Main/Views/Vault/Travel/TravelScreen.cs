using System.Collections.Generic;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class VaultModal
    {
        public partial class TravelScreen : RishElement<NoProps, TravelScreenState>
        {
            private static readonly List<DeployableType> FilterableTypes = new()
            {
                DeployableType.Boat,
                DeployableType.Cache,
                DeployableType.Cart,
                DeployableType.Mount,
                DeployableType.Stall
            };

            protected override Element Render()
            {
                var filterTiles = new Children();

                foreach (var filterableType in FilterableTypes)
                {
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
                            Deployables.Create(searchText: State.searchText, sortType: State.sortType, filterType: State.filterType)
                        }),
                    borderDetails: RTLDetails.VerySimple());
            }

            private void SetSearchText(string value) => SetSearchText((RishString)value);

            private void OnFilterTileClicked(int index)
            {
                var movementType = FilterableTypes[index];

                if (State.filterType == movementType)
                {
                    SetFilterType(null);
                    return;
                }

                SetFilterType(movementType);
            }
        }

        [RishValueType]
        public struct TravelScreenState
        {
            public RishString searchText;
            public SortType? sortType;
            public DeployableType? filterType;
        }
    }
}