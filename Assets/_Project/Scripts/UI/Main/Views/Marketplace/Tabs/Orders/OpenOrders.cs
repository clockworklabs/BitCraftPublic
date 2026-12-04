using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class MarketplaceOrdersTab
    {
        public partial class OpenOrders : RishElement<OpenOrdersProps>
        {
            protected override Element Render()
            {
                var orders = new Children();
                foreach (var entityId in Props.orders)
                {
                    orders.Add(OpenListing.Create(entityId: entityId, claimEntityId: Props.claimEntityId, action: Inspect));
                }

                return VStack.Create(
                    gap: 1,
                    children: new Children
                    {
                        HStack.Create(
                            className: new ClassName
                            {
                                "marketplace-orders-header",
                                "align-items-center"
                            },
                            gap: 3,
                            children: new Children
                            {
                                H4.Create(text: Props.title),
                                FlexibleRTL.Create(className: "flex-grow-1")
                            }),
                        orders.Count > 0
                            ? MarketplaceModal.ListingsTable.Create(
                                tab: MarketplaceModal.Tabs.Orders,
                                interaction: MarketplaceModal.Listing.InteractionType.Edit,
                                children: orders)
                            : Empty.Create(text: Props.emptyText)
                    });
            }

            private void Inspect(ulong entityId) => Props.onInspection?.Invoke(entityId);
        }

        [RishValueType]
        public struct OpenOrdersProps
        {
            public RishString title;
            public RishString emptyText;
            public ulong claimEntityId;
            public ulong buildingEntityId;
            public RishList<ulong> orders;

            [IgnoreComparison]
            public Action<ulong> onInspection;
        }
    }
}