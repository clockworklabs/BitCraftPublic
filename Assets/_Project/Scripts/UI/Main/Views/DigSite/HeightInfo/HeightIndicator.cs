using System;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class DigSiteModal
    {
        public partial class HeightIndicator : RishElement<DigSiteHeightIndicatorProps>
        {
            public enum Alignment { Center, Bottom, Top }

            protected override Element Render() => HStack.Create(
                className: new ClassName
                {
                    "w-100",
                    Props.alignment switch
                    {
                        Alignment.Center => "align-items-center",
                        Alignment.Bottom => new ClassName
                        {
                            "dig-site-height-bottom-aligned",
                            "align-items-end"
                        },
                        Alignment.Top => new ClassName
                        {
                            "dig-site-height-top-aligned",
                            "align-items-start"
                        },
                        _ => throw new ArgumentOutOfRangeException()
                    }
                },
                gap: 1,
                children: new Children
                {
                    Props.showRTL
                        ? FlexibleRTL.Create(
                            className: "flex-grow-1")
                        : Div.Create(className: "flex-grow-1"),
                    VStack.Create(
                        children: new Children
                        {
                            !Props.showRTL && Props.alignment == Alignment.Top
                                ? Div.Create(
                                    className: "alpha-8",
                                    children: Icon.Create(
                                        size: 3,
                                        symbol: BasicIcons.ChevronUp))
                                : Element.Null,
                            Props.content,
                            !Props.showRTL && Props.alignment == Alignment.Bottom
                                ? Div.Create(
                                    className: "alpha-8",
                                    children: Icon.Create(
                                        size: 3,
                                        symbol: BasicIcons.ChevronDown))
                                : Element.Null
                        })
                });
        }

        [RishValueType]
        public struct DigSiteHeightIndicatorProps
        {
            public HeightIndicator.Alignment alignment;
            public Element content;
            public bool showRTL;
        }
    }
}