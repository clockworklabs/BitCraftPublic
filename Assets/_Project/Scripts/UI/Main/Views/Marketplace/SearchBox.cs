using System;
using Motion;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class MarketplaceModal
    {
        public partial class SearchBox : RishElement<SearchBoxProps, SearchBoxState>
        {
            protected override Element Render() => ComplexContainer.Create(
                className: "p-4",
                borderDetails: 3,
                content: VStack.Create(
                    gap: 2,
                    children: new Children
                    {
                        SearchBar.Create(
                            value: Props.data.search,
                            placeholder: "Search marketplace",
                            onChange: OnSearch),
                        SmallButton.Create(
                            action: ToggleExpanded,
                            label: State.expanded
                                ? "Hide Filters"
                                : "Show Filters",
                            icon: State.expanded
                                ? BasicIcons.ChevronUp
                                : BasicIcons.ChevronDown,
                            type: SmallButton.Type.Secondary),
                        State.expanded
                            ? HStack.Create(
                                className: "align-items-center",
                                gap: 2,
                                children: new Children
                                {
                                    HStack.Create(
                                        className: new ClassName
                                        {
                                            "flex-basis-50",
                                            "align-items-center"
                                        },
                                        gap: 3,
                                        children: new Children
                                        {
                                            P.Create(text: "Show Unavailable:"),
                                            FlexibleRTL.Create(className: "flex-grow-1"),
                                            Toggle.Create(on: Props.data.showUnavailable.HasValue ? Props.data.showUnavailable.Value : Props.data.defaultShowValue, action: OnShowUnavailable)
                                        }),
                                    HStack.Create(
                                        className: new ClassName
                                        {
                                            "flex-basis-50",
                                            "align-items-center"
                                        },
                                        gap: 3,
                                        children: new Children
                                        {
                                            P.Create(text: "Show Tiers:"),
                                            FlexibleRTL.Create(className: "flex-grow-1"),
                                            TierDropdown.Create(
                                                className: "flex-basis-50",
                                                value: Props.data.tier,
                                                onChange: OnTier)
                                        })
                                })
                            : Element.Null
                    }));

            private void ToggleExpanded() => SetExpanded(!State.expanded);

            private void OnSearch(string value) => OnChange(new SearchData(Props.data) { search = value });
            private void OnTier(int value) => OnChange(new SearchData(Props.data) { tier = value });
            private void OnShowUnavailable(bool value) => OnChange(new SearchData(Props.data) { showUnavailable = value });

            private void OnChange(SearchData data) => Props.onChange?.Invoke(data);
        }

        [RishValueType]
        public struct SearchData
        {
            public RishString search;
            public int tier;
            public bool? showUnavailable;
            public bool defaultShowValue;

            public SearchData(SearchData other)
            {
                search = other.search;
                tier = other.tier;
                showUnavailable = other.showUnavailable;
                defaultShowValue = other.defaultShowValue;
            }
        }

        [RishValueType]
        public struct SearchBoxProps
        {
            public SearchData data;

            [IgnoreComparison]
            public Action<SearchData> onChange;
        }

        [RishValueType]
        public struct SearchBoxState
        {
            public bool expanded;
        }
    }
}