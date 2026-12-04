using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class HexiteExchange
    {
        public partial class Wallet : RishElement<WalletProps>
        {
            protected override Element Render() => ComplexContainer.Create(
                className: new ClassName
                {
                    "hexite-exchange-wallet",
                    "justify-content-center"
                },
                borderDetails: 3,
                content: HStack.Create(
                    className: new ClassName
                    {
                        "align-items-center",
                        "justify-content-center",
                        "p-5",
                        "themed",
                        "text-gold",
                        "dm-text-sand",
                    },
                    gap: 2,
                    children: new Children
                    {
                        Icon.Create(size: 3, symbol: BasicIcons.HexiteShard),
                        H4.Create(text: Props.shards.ToString("N0"))
                    }
                ));
        }

        [RishValueType]
        public struct WalletProps
        {
            public uint shards;
        }
    }
}