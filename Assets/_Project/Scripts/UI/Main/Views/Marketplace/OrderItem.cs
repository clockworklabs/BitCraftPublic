using System;
using RishUI;
using Roots;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class MarketplaceModal
    {
        public partial class OrderItem : RishElement<OrderItemProps>
        {
            protected override Element Render()
            {
                var progress = Props.highlight / (float)Props.order.total;
                return Div.Create(
                    children: new Children
                    {
                        MotionDiv.Create(
                            className: new ClassName
                            {
                                "position-absolute",
                                "top-0",
                                "bottom-0",
                                "left-0",
                                "overflow-hidden"
                            },
                            initial: new Initial
                            {
                                right = false
                            },
                            animate: new Target
                            {
                                right = Length.Percent(100 - progress * 100)
                            },
                            children: Square.Create(
                                className: new ClassName
                                {
                                    "position-absolute",
                                    "top-0",
                                    "bottom-0",
                                    "left-0",
                                    "tint-sand--20"
                                },
                                style: new Style
                                {
                                    right = Length.Percent(-100 / progress)
                                },
                                radius: 1)),
                        FadeDiv.Create(
                            className: "absolute-fill",
                            visible: Props.highlight > 0,
                            children: Square.Create(
                                className: new ClassName
                                {
                                    "absolute-fill",
                                    "tint-sand--50"
                                },
                                radius: 1,
                                outline: true)),
                        HStack.Create(
                            className: new ClassName
                            {
                                "py-2",
                                "px-3",
                                "align-items-center",
                                "justify-content-between"
                            },
                            gap: 2,
                            children: new Children
                            {
                                HexcoinLabel.Create(value: Props.order.unitPrice, labelHierarchy: HexcoinLabel.LabelHierarchy.H6),
                                H6.Create(
                                    className: new ClassName
                                    {
                                        "text-gold",
                                        "text-right"
                                    },
                                    text: $"{Props.order.total}")
                            })
                    });
            }
        }

        public struct Order
        {
            public int unitPrice;
            public int total;

            public static Order operator +(Order left, Order right)
            {
                if (left.unitPrice != right.unitPrice) throw new ArgumentException("Both orders should have the same unit price");

                return new Order { unitPrice = left.unitPrice, total = left.total + right.total };
            }
            public static Order operator -(Order left, Order right)
            {
                if (left.unitPrice != right.unitPrice) throw new ArgumentException("Both orders should have the same unit price");

                return new Order { unitPrice = left.unitPrice, total = left.total - right.total };
            }
        }

        [RishValueType]
        public struct OrderItemProps
        {
            public Order order;
            public int highlight;
        }
    }
}