using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class HexiteExchange
    {
        public partial class Header : RishElement<HeaderProps>
        {
            protected override Element Render()
            {
                return HStack.Create(
                    className: "align-items-center",
                    gap: 7,
                    children: new Children
                    {
                        HStack.Create(
                            className: "align-items-center",
                            gap: 3,
                            children: new Children
                            {
                                Props.canGoBack
                                    ? CloseButton.Create(iconOverride: BasicIcons.ArrowLeft, color: CloseButton.Color.Azure, action: SappyProps.BackAction)
                                    : Icon.Create(size: 7, symbol: Props.icon),
                                VStack.Create(
                                    gap: 3,
                                    children: new Children
                                    {
                                        H5.Create(text: "Hexite Exchange"),
                                        H1.Create(text: Props.title)
                                    })
                            }),
                        FlexibleRTL.Create(className: "flex-grow-1"),
                        HStack.Create(
                            className: "align-items-center",
                            gap: 3,
                            children: new Children
                            {
                                Props.extra,
                                Wallet.Create(shards: Props.shards)
                            })
                    });
            }
        }

        [RishValueType]
        public struct HeaderProps
        {
            public RishString icon;
            public RishString title;
            public Element extra;

            public uint shards;

            public bool canGoBack;

            public Action backAction;
        }
    }
}