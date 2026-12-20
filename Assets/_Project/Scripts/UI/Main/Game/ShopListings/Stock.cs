using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class ShopListing
    {
        public partial class Stock : RishElement<ShopListingStockProps>
        {
            protected override Element Render()
            {
                var outOfStock = Props.shopStock <= 0;

                var total = Props.shopTotal == int.MaxValue
                    ? $"<style=icon>{{0}}</style>|~{BasicIcons.Infinite}"
                    : $"{Props.shopTotal}";

                return Square.Create(
                    className: new ClassName
                    {
                        "listing-stock",
                        "align-self-stretch",
                        "justify-content-center",
                        "text-middle-center",
                        "px-2",
                        "themed",
                        Props.hovered
                            ? "tint-paper--05"
                            : "tint-azure--05"
                    },
                    children: VStack.Create(
                        children: new Children
                        {
                            Props.isNPCStore
                                ? Children.Null
                                : new Children
                                {
                                    P.Create(className: outOfStock ? "text-red" : null, text: $"{Props.shopStock}"),
                                    FlexibleRTL.Create()
                                },
                            P.Create(text: total, enableRichText: true)
                        }));
            }
        }

        [RishValueType]
        public struct ShopListingStockProps
        {
            public bool isNPCStore;
            public int shopStock;
            public int shopTotal;
            public bool hovered;
        }
    }
}