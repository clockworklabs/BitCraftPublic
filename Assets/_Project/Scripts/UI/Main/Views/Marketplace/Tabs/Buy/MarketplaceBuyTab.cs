using System;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class MarketplaceBuyTab : RishElement<MarketplaceBuyTabProps>
    {
        protected override Element Render()
        {
            var searchData = Props.searchData;
            searchData.defaultShowValue = false;

            return MarketplaceModal.SearchableContent.Create(
                searchData: searchData,
                onSearch: Sappy.OnSearch,
                content: HStack.Create(
                    className: "flex-grow-1",
                    gap: 3,
                    children: new Children
                    {
                        CategoriesFilter.Create(tag: Props.tagFilter, /*showUnavailable: searchData.showUnavailable ?? searchData.defaultShowValue,*/ onTagFilter: Sappy.OnTagFilter),
                        Listings.Create(
                            buildingEntityId: Props.buildingEntityId,
                            claimEntityId: Props.claimEntityId,
                            searchData: searchData,
                            tagFilter: Props.tagFilter,
                            onInspection: Sappy.Inspect)
                    }));
        }

        [SapTarget]
        private void Inspect(Element element) => OnInspection(element);
        [SapTarget]
        private void OnSearch(MarketplaceModal.SearchData v) => RishOnSearch(v);
        [SapTarget]
        private void OnTagFilter(string v) => RishOnTagFilter(v);
    }

    [RishValueType]
    public struct MarketplaceBuyTabProps
    {
        public MarketplaceModal.SearchData searchData;
        public RishString tagFilter;
        public ulong buildingEntityId;
        public ulong claimEntityId;

        public Action<MarketplaceModal.SearchData> onSearch;
        public Action<string> onTagFilter;
        public Action<Element> onInspection;
    }
}