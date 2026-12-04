using RishUI;
using BaseEmpty = BitCraft.UI.Randy.Empty;

namespace BitCraft.UI.Randy
{
    public partial class MarketplaceOrdersTab
    {
        public partial class Empty : RishElement<EmptyProps>
        {
            protected override Element Render() => BaseEmpty.Create(
                className: "marketplace-orders-empty",
                text: Props.text);
        }

        [RishValueType]
        public struct EmptyProps
        {
            public RishString text;
        }
    }
}