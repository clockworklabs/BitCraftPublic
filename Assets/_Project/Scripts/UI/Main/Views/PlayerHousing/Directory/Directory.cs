using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class PlayerHousingModal
    {
        public partial class Directory : RishElement<DirectoryProps, DirectoryState>
        {
            protected override Element Render() => VStack.Create(
                className: "flex-grow-1",
                gap: 3,
                children: new Children
                {
                    HStack.Create(
                        className: "align-items-center",
                        gap: 2,
                        children: new Children
                        {
                            SmallButton.Create(action: GoBack, icon: BasicIcons.ChevronLeft),
                            H4.Create(className: "flex-grow-1", text: "Visit a room"),
                            SearchBar.Create(
                                className: "player-housing-search-bar",
                                value: State.search,
                                onChange: SetSearch,
                                placeholder: "Search",
                                size: AbstractInputField.Size.Small)
                        }),
                    DirectoryList.Create(
                        entityId: Props.entityId,
                        empireEntityId: Props.empireEntityId,
                        claimEntityIds: Props.claimEntityIds,
                        search: State.search,
                        onNavigation: OnNavigation)
                });

            private void GoBack() => OnNavigation(NavigationRoute.Home, 0);

            private void SetSearch(string v) => SetSearch((RishString)v);

            private void OnNavigation(NavigationRoute route, ulong entityId) => Props.onNavigation?.Invoke(route, entityId);
        }

        [RishValueType]
        public struct DirectoryProps
        {
            public ulong entityId;

            public ulong empireEntityId;
            public RishList<ulong> claimEntityIds;

            [IgnoreComparison]
            public Action<NavigationRoute, ulong> onNavigation;
        }

        [RishValueType]
        public struct DirectoryState
        {
            public RishString search;
        }
    }
}