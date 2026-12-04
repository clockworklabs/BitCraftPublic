using System;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class HexiteExchange
    {
        public partial class Screen : RishElement<ScreenProps>
        {
            protected override Element Render() => Div.Create(
                className: "flex-grow-1",
                children: new Children
                {
                    VStack.Create(
                        className: new ClassName
                        {
                            "hexite-exchange-screen",
                            Props.tab switch
                            {
                                Tab.PremiumItems => "hexite-exchange-premium-items",
                                Tab.Services => "hexite-exchange-services",
                                Tab.HexiteShards => "hexite-exchange-hexite-shards",
                            },
                            "flex-grow-1",
                            "p-8"
                        },
                        gap: 5,
                        children: new Children
                        {
                            Header.Create(
                                icon: GetIcon(Props.tab),
                                title: GetTitle(Props.tab),
                                shards: Props.shards,
                                extra: Props.extraHeader,
                                canGoBack: Props.canGoBack,
                                backAction: SappyProps.BackAction),
                            Props.content
                        }),
                    Image.Create(
                        className: new ClassName
                        {
                            "position-absolute",
                            "hexite-exchange-tabs-background",
                            "themed",
                            "tint-sand--50",
                            "dm-tint-wine--50",
                            "pointer-none"
                        },
                        spriteAddress: "UI/hexiteexchange-background-tabs")
                });
        }

        [RishValueType]
        public struct ScreenProps
        {
            public Tab tab;
            public Element extraHeader;
            public Element content;

            public uint shards;

            public bool canGoBack;

            public Action backAction;
        }
    }
}