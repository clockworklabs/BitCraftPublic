using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class ShopListing
    {
        public partial class Content : RishElement<ContentProps>
        {
            protected override Element Render() => Square.Create(
                radius: 2,
                className: new ClassName
                {
                    "themed",
                    "overflow-hidden",
                    Props.state switch
                    {
                        ButtonState.Hover => "text-paper",
                        _ => "text-azure"
                    },
                    Props.state switch
                    {
                        ButtonState.Hover => "tint-azure",
                        _ => "tint-white--0"
                    }
                },
                children: new Children
                {
                    Square.Create(
                        radius: 2,
                        outline: true,
                        className: new ClassName
                        {
                            "absolute-fill",
                            "themed",
                            Props.state switch
                            {
                                ButtonState.Normal => "tint-azure--10",
                                ButtonState.Pressed => "tint-azure",
                                _ => "tint-azure--0"
                            }
                        }),
                    HStack.Create(
                        gap: 3,
                        className: new ClassName
                        {
                            "p-2",
                            "align-items-center"
                        },
                        children: new Children
                        {
                            Props.state != ButtonState.Loading
                                ? new Children
                                {
                                    Div.Create(className: "listing-offer-entity", children: Props.offersContent),//ShopModalCommon.CreateItemElement(Props.offer, Props.shopStock <= 0)),
                                    VStack.Create(
                                        className: new ClassName
                                        {
                                            "flex-grow-1",
                                            "text-middle-left"
                                        },
                                        children: new Children
                                        {
                                            H6.Create(text: Props.offerName),
                                            Props.extraRequirementsContent
                                        }),
                                    Stock.Create(
                                        hovered: Props.state == ButtonState.Hover,
                                        isNPCStore: Props.isNPCStore,
                                        shopStock: Props.shopStock,
                                        shopTotal: Props.shopTotal)
                                }
                                : Div.Create(className: "listing-offer-entity"),
                            Props.requirementsContent
                        })
                });
        }


        [RishValueType]
        public struct ContentProps
        {
            public ButtonState state;

            public bool isNPCStore;
            public int shopStock;
            public int shopTotal;
            public RishString offerName;
            public Element offersContent;

            public Element requirementsContent;
            public Element extraRequirementsContent;
        }
    }
}