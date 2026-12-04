using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class MarketplaceModal
    {
        public partial class ListingsTable : RishElement<ListingsTableProps>
        {
            protected override Element Render() => VStack.Create(
                name: Props.attributes.name,
                className: Props.attributes.className,
                style: Props.attributes.style,
                gap: 1,
                children: new Children
                {
                    HStack.Create(
                        className: new ClassName
                        {
                            "themed",
                            "text-gold",
                            Props.tab == Tabs.Orders && Props.interaction != Listing.InteractionType.Regular
                                ? "pl-1"
                                : "px-1",
                            "py-2"
                        },
                        gap: 3,
                        children: new Children
                        {
                            H5.Create(
                                className: "flex-grow-1",
                                text: Props.tab switch
                                {
                                    Tabs.Buy => "Listings",
                                    Tabs.Sell => "Inventory",
                                    Tabs.Orders => "Order"
                                }),
                            Props.interaction != Listing.InteractionType.Claim
                                ? H5.Create(className: "marketplace-listing-unit-price", text: "Unit Price")
                                : Element.Null,
                            HStack.Create(
                                gap: 2,
                                children: new Children
                                {
                                    H5.Create(
                                        className: new ClassName
                                        {
                                            "marketplace-listing-amount",
                                            "text-right"
                                        },
                                        text: Props.tab switch
                                        {
                                            Tabs.Buy => "Availability",
                                            Tabs.Sell => "Stock",
                                            Tabs.Orders => "Status"
                                        }),
                                    Props.tab == Tabs.Orders && Props.interaction != Listing.InteractionType.Regular
                                        ? Div.Create(className: "marketplace-listing-button")
                                        : Element.Null
                                })
                        }),
                    Props.interaction == Listing.InteractionType.Regular
                        ? VScrollView.Create(
                            className: "flex-grow-1",
                            gap: 1,
                            elementsSize: Props.grouped ? null : 76,
                            children: Props.children)
                        : VStack.Create(
                            gap: 1,
                            children: Props.children)
                });
        }

        [RishValueType]
        public struct ListingsTableProps
        {
            [Expand]
            public VisualAttributes attributes;

            public Tabs tab;
            public Listing.InteractionType interaction;
            public bool grouped;

            public Children children;
        }
    }
}
