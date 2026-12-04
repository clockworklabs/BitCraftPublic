using System;
using Motion;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class ShopFilters : RishElement<ShopFiltersProps, ShopFiltersState>
    {
        protected override Element Render() => ComplexContainer.Create(
            borderDetails: 3,
            content: VStack.Create(
                className: new ClassName
                {
                    "p-4",
                    Props.disabled ? "alpha-20" : null
                },
                gap: 2,
                children: new Children
                {
                    SearchBar.Create(
                        value: Props.data.search,
                        placeholder: "Search",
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
                        ? new Children
                        {
                            Props.filterByLocation
                                ? SearchBar.Create(
                                    value: Props.data.locationSearch,
                                    placeholder: "Location Filter",
                                    onChange: OnLocationSearch)
                                : Element.Null,
                            HStack.Create(
                                gap: 2,
                                children: new Children
                                {
                                    TierDropdown.Create(
                                        className: "flex-basis-50",
                                        value: Props.data.tier,
                                        onChange: OnTier),
                                    ItemTypeDropdown.Create(
                                        className: "flex-basis-50",
                                        value: Props.data.type,
                                        onChange: OnType)
                                }),
                            Props.basic
                                ? Element.Null
                                : new Children
                                {
                                    HStack.Create(
                                        className: "align-items-center",
                                        gap: 3,
                                        children: new Children
                                        {
                                            P.Create(className: Props.data.marketOnly ? "alpha-20" : null,text: "Show Sold Out:"),
                                            FlexibleRTL.Create(className: "flex-grow-1"),
                                            Toggle.Create(
                                                on: Props.data.showOutOfStock,
                                                disabled: Props.data.marketOnly,
                                                action: OnShowOutOfStock)
                                        }),
                                    // HStack.Create(
                                    //     className: "align-items-center",
                                    //     gap: 3,
                                    //     children: new Children
                                    //     {
                                    //         P.Create(text: "Show Market Orders Only:"),
                                    //         FlexibleRTL.Create(className: "flex-grow-1"),
                                    //         Toggle.Create(on: Props.data.marketOnly, action: OnMarketOnly)
                                    //     })
                                }
                        }
                        : Element.Null,
                    Props.disabled
                        ? Div.Create(
                            className: new ClassName
                            {
                                "absolute-fill",
                                "pointer-detection"
                            })
                        : Element.Null
                }));

        private void ToggleExpanded() => SetExpanded(!State.expanded);
        private void OnTier(int value) => OnChange(new ShopFilterData(Props.data)
        {
            tier = value
        });
        private void OnType(ItemFilterType value) => OnChange(new ShopFilterData(Props.data)
        {
            type = value
        });
        private void OnShowOutOfStock(bool value) => OnChange(new ShopFilterData(Props.data)
        {
            showOutOfStock = value
        });
        private void OnMarketOnly(bool value) => OnChange(new ShopFilterData(Props.data)
        {
            marketOnly = value
        });

        private void OnSearch(string value) => OnChange(new ShopFilterData(Props.data)
        {
            search = value
        });

        private void OnLocationSearch(string value) => OnChange(new ShopFilterData(Props.data)
        {
            locationSearch = value
        });

        private void OnChange(ShopFilterData data)
        {
            if (Props.disabled) return;

            Props.onChange?.Invoke(data);
        }
    }

    [RishValueType]
    public struct ShopFilterData
    {
        public RishString search;
        public RishString locationSearch;
        public int tier;
        public ItemFilterType type;
        public bool showOutOfStock;
        public bool marketOnly;

        public ShopFilterData(ShopFilterData other)
        {
            search = other.search;
            locationSearch = other.locationSearch;
            tier = other.tier;
            type = other.type;
            showOutOfStock = other.showOutOfStock;
            marketOnly = other.marketOnly;
        }
    }

    [RishValueType]
    public struct ShopFiltersProps
    {
        public ShopFilterData data;
        public bool filterByLocation;
        public bool basic;
        public bool disabled;

        [IgnoreComparison]
        public Action<ShopFilterData> onChange;
    }

    [RishValueType]
    public struct ShopFiltersState
    {
        public bool expanded;
    }
}