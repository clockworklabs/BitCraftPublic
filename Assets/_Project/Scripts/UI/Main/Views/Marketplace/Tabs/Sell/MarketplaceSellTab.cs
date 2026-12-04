using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class MarketplaceSellTab : RishElement<MarketplaceSellTabProps>
    {
        protected override Element Render()
        {
            var searchData = Props.searchData;
            searchData.defaultShowValue = true;

            return MarketplaceModal.SearchableContent.Create(
                onSearch: OnSearch,
                searchData: searchData,
                content: Listings.Create(
                    buildingEntityId: Props.buildingEntityId,
                    claimEntityId: Props.claimEntityId,
                    searchData: searchData,
                    onInspection: Inspect));
        }
        private void Inspect(Element element) => Props.onInspection?.Invoke(element);

        private void OnSearch(MarketplaceModal.SearchData v) => Props.onSearch?.Invoke(v);
    }

    [RishValueType]
    public struct MarketplaceSellTabProps
    {
        public MarketplaceModal.SearchData searchData;
        public ulong buildingEntityId;
        public ulong claimEntityId;

        [IgnoreComparison]
        public Action<MarketplaceModal.SearchData> onSearch;
        [IgnoreComparison]
        public Action<Element> onInspection;
    }
}