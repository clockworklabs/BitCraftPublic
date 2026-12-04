using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class WaystoneModal
    {
        public partial class Filters : RishElement<FiltersProps>
        {
            protected override Element Render() => SearchBar.Create(
                className: "flex-grow-1",
                disabled: Props.disabled,
                value: Props.data.search,
                placeholder: "Search waystones",
                onChange: OnSearch);

            private void OnSearch(string value) => Props.onChange?.Invoke(new FilterData { search = value });
        }

        [RishValueType]
        public struct FilterData
        {
            public RishString search;

            public FilterData(FilterData other)
            {
                search = other.search;
            }
        }

        [RishValueType]
        public struct FiltersProps
        {
            public FilterData data;
            public bool disabled;

            [IgnoreComparison]
            public Action<FilterData> onChange;
        }
    }
}