using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class MarketplaceModal
    {
        public partial class SearchableContent : RishElement<SearchableContentProps>
        {
            protected override Element Render() => VStack.Create(
                className: "flex-grow-1",
                gap: 3,
                children: new Children
                {
                    SearchBox.Create(data: Props.searchData, onChange: OnChange),
                    Props.content
                });

            private void OnChange(SearchData value) => Props.onSearch?.Invoke(value);
        }

        [RishValueType]
        public struct SearchableContentProps
        {
            public SearchData searchData;
            public Element content;

            [IgnoreComparison]
            public Action<SearchData> onSearch;
        }
    }
}