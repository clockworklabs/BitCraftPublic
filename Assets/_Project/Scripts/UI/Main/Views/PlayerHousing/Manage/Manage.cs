using System;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class PlayerHousingModal
    {
        public partial class Manage : RishElement<ManageProps, ManageState>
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
                            H4.Create(className: "flex-grow-1", text: "Manage Houses"),
                            SearchBar.Create(
                                className: "player-housing-search-bar",
                                value: State.search,
                                onChange: SetSearch,
                                placeholder: "Search",
                                size: AbstractInputField.Size.Small)
                        }),
                    ComplexContainer.Create(
                        borderDetails: 4,
                        content: VStack.Create(
                            className: "p-5",
                            gap: 3,
                            children: new Children
                            {
                                HStack.Create(
                                    children: new Children
                                    {
                                        P.Create(text: "Occupancy"),
                                        FlexibleRTL.Create(className: "flex-grow-1"),
                                        H6.Create(text: $"{{0}} / {{1}} Occupied|~{Props.occupiedSlotsCount}|~{Props.totalSlotsCount}")
                                    }),
                                HStack.Create(
                                    children: new Children
                                    {
                                        P.Create(text: "Daily Income"),
                                        FlexibleRTL.Create(className: "flex-grow-1"),
                                        H6.Create(text: $"{{0}} Hexcoin / Day|~{Props.incomePerTenant * Props.occupiedSlotsCount}")
                                    }),
                                HStack.Create(
                                    children: new Children
                                    {
                                        P.Create(text: "Daily Income"),
                                        FlexibleRTL.Create(className: "flex-grow-1"),
                                        H6.Create(text: $"{{0}} Hexcoin / Tenant|~{Props.incomePerTenant}")
                                    })
                            })),
                    ManageList.Create(entityId: Props.entityId, onOverlay: OnOverlay),
                    // SmallButton.Create(action: Deconstruct, label: "Prepare for deconstruction", type: SmallButton.Type.Secondary) // TODO
                });

            private void GoBack() => Props.onNavigation?.Invoke(NavigationRoute.Home);

            private void Deconstruct()
            {
                using (ManagedContext.New())
                {
                    OnOverlay(DeconstructOverlay.Create(entityId: Props.entityId, closeOverlay: CloseOverlay));
                }
            }

            private void SetSearch(string v) => SetSearch((RishString)v);

            private void OnOverlay(Element value) => Props.onOverlay?.Invoke(value);
            private void CloseOverlay() => OnOverlay(Element.Null);
        }

        [RishValueType]
        public struct ManageProps
        {
            public ulong entityId;
            public int totalSlotsCount;
            public int occupiedSlotsCount;
            public int incomePerTenant;

            [IgnoreComparison]
            public Action<NavigationRoute> onNavigation;

            [IgnoreComparison]
            public Action<Element> onOverlay;
        }

        [RishValueType]
        public struct ManageState
        {
            public RishString search;
        }
    }
}