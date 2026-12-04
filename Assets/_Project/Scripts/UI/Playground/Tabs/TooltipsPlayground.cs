using RishUI;
using RishUI.MemoryManagement;
using Roots;

namespace BitCraft.UI.Randy.Playground
{
    public partial class Playground
    {
        [RequiresManagedContext]
        private static Tab TooltipsTab => new Tab { title = "Tooltips", modalContent = TooltipsPlayground.Create() };

        public partial class TooltipsPlayground : RishElement
        {
            protected override Element Render() => Container.Create(content: VStack.Create(
                children: new Children {
                    Row.Create(children: new Children
                    {
                        Col.Create(children: SmallExample.Create(anchor: TooltipAnchor.Top, showTip: true)),
                        Col.Create(children: SmallExample.Create(anchor: TooltipAnchor.RightTop, showTip: true)),
                        Col.Create(children: SmallExample.Create(anchor: TooltipAnchor.RightMiddle, showTip: true)),
                        Col.Create(children: SmallExample.Create(anchor: TooltipAnchor.RightBottom, showTip: true)),
                        Col.Create(children: SmallExample.Create(anchor: TooltipAnchor.Bottom, showTip: true)),
                        Col.Create(children: SmallExample.Create(anchor: TooltipAnchor.LeftBottom, showTip: true)),
                        Col.Create(children: SmallExample.Create(anchor: TooltipAnchor.LeftMiddle, showTip: true)),
                        Col.Create(children: SmallExample.Create(anchor: TooltipAnchor.LeftTop, showTip: true)),
                    }),
                    Row.Create(children: new Children
                    {
                        Col.Create(children: SmallExample.Create(anchor: TooltipAnchor.Top)),
                        Col.Create(children: SmallExample.Create(anchor: TooltipAnchor.RightTop)),
                        Col.Create(children: SmallExample.Create(anchor: TooltipAnchor.RightMiddle)),
                        Col.Create(children: SmallExample.Create(anchor: TooltipAnchor.RightBottom)),
                        Col.Create(children: SmallExample.Create(anchor: TooltipAnchor.Bottom)),
                        Col.Create(children: SmallExample.Create(anchor: TooltipAnchor.LeftBottom)),
                        Col.Create(children: SmallExample.Create(anchor: TooltipAnchor.LeftMiddle)),
                        Col.Create(children: SmallExample.Create(anchor: TooltipAnchor.LeftTop)),
                    }),
                    Row.Create(children: new Children
                    {
                        Col.Create(children: LargeExample.Create(anchor: TooltipAnchor.Top, showTip: true)),
                        Col.Create(children: LargeExample.Create(anchor: TooltipAnchor.RightTop, showTip: true)),
                        Col.Create(children: LargeExample.Create(anchor: TooltipAnchor.RightMiddle, showTip: true)),
                        Col.Create(children: LargeExample.Create(anchor: TooltipAnchor.RightBottom, showTip: true)),
                        Col.Create(children: LargeExample.Create(anchor: TooltipAnchor.Bottom, showTip: true)),
                        Col.Create(children: LargeExample.Create(anchor: TooltipAnchor.LeftBottom, showTip: true)),
                        Col.Create(children: LargeExample.Create(anchor: TooltipAnchor.LeftMiddle, showTip: true)),
                        Col.Create(children: LargeExample.Create(anchor: TooltipAnchor.LeftTop, showTip: true)),
                    }),
                    Row.Create(children: new Children
                    {
                        Col.Create(children: LargeExample.Create(anchor: TooltipAnchor.Top)),
                        Col.Create(children: LargeExample.Create(anchor: TooltipAnchor.RightTop)),
                        Col.Create(children: LargeExample.Create(anchor: TooltipAnchor.RightMiddle)),
                        Col.Create(children: LargeExample.Create(anchor: TooltipAnchor.RightBottom)),
                        Col.Create(children: LargeExample.Create(anchor: TooltipAnchor.Bottom)),
                        Col.Create(children: LargeExample.Create(anchor: TooltipAnchor.LeftBottom)),
                        Col.Create(children: LargeExample.Create(anchor: TooltipAnchor.LeftMiddle)),
                        Col.Create(children: LargeExample.Create(anchor: TooltipAnchor.LeftTop)),
                    }),
                    Row.Create(children: new Children
                    {
                        Col.Create(children: ComplexExample.Create(anchor: TooltipAnchor.Top)),
                        Col.Create(children: ComplexExample.Create(anchor: TooltipAnchor.RightTop)),
                        Col.Create(children: ComplexExample.Create(anchor: TooltipAnchor.RightMiddle)),
                        Col.Create(children: ComplexExample.Create(anchor: TooltipAnchor.RightBottom)),
                        Col.Create(children: ComplexExample.Create(anchor: TooltipAnchor.Bottom)),
                        Col.Create(children: ComplexExample.Create(anchor: TooltipAnchor.LeftBottom)),
                        Col.Create(children: ComplexExample.Create(anchor: TooltipAnchor.LeftMiddle)),
                        Col.Create(children: ComplexExample.Create(anchor: TooltipAnchor.LeftTop)),
                    }),
                    Row.Create(children: new Children
                    {
                        Col.Create(children: SimpleInfo.Create(text: "More Info", side: Info.TooltipSide.Top)),
                        Col.Create(children: SimpleInfo.Create(title: "Title", text: "More Info", side: Info.TooltipSide.Right)),
                        Col.Create(children: SimpleInfo.Create(title: "Title", text: "More Info", side: Info.TooltipSide.Bottom)),
                        Col.Create(children: SimpleInfo.Create(text: "More Info", side: Info.TooltipSide.Left))
                    })
                }));

            // TODO: This should be in a separate file
            private partial class SmallExample : RishElement<ExampleProps>
            {
                protected override Element Render() => SimpleTooltip.Create(
                    content: Div.Create(
                        className: new ClassName
                        {
                            "tooltip-example",
                            "pointer-detection"
                        },
                        children: SimpleContainer.Create(content: Div.Create(className: new ClassName
                        {
                            "flex-grow-1",
                            "pointer-detection",
                            "justify-content-center",
                            "text-center",
                            "align-items-center"
                        }, children: H6.Create(text: "Cell w/ Simple Tooltip")))),
                    text: "Simple Tooltip Simple Tooltip Simple Tooltip\nSimple Tooltip Simple Tooltip\nSimple Tooltip\nSimple Tooltip Simple Tooltip Simple Tooltip\nSimple Tooltip Simple Tooltip\nSimple Tooltip\nSimple Tooltip Simple Tooltip Simple Tooltip\nSimple Tooltip Simple Tooltip\nSimple Tooltip",
                    anchor: Props.anchor,
                    showTip: Props.showTip);
            }

            // TODO: This should be in a separate file
            private partial class LargeExample : RishElement<ExampleProps>
            {
                protected override Element Render() => LargeTooltip.Create(
                    content: Div.Create(
                        className: new ClassName
                        {
                            "tooltip-example",
                            "pointer-detection"
                        },
                        children: SimpleContainer.Create(content: Div.Create(className: new ClassName
                        {
                            "flex-grow-1",
                            "pointer-detection",
                            "justify-content-center",
                            "text-center",
                            "align-items-center"
                        }, children: H6.Create(text: "Cell w/ Large Tooltip")))),
                    tooltip: new LargeTooltip.Details
                    {
                        content = VStack.Create(
                            gap: 2,
                            children: new Children
                            {
                                H3.Create(text: "Large Tooltip"),
                                P.Create(text: LoremIpsum)
                            })
                    },
                    anchor: Props.anchor,
                    showTip: Props.showTip);
            }

            // TODO: This should be in a separate file
            private partial class ComplexExample : RishElement<ExampleProps>
            {
                protected override Element Render() => LargeTooltip.Create(
                    content: Div.Create(
                        className: new ClassName
                        {
                            "tooltip-example",
                            "pointer-detection"
                        },
                        children: SimpleContainer.Create(content: Div.Create(className: new ClassName
                        {
                            "flex-grow-1",
                            "pointer-detection",
                            "justify-content-center",
                            "text-center",
                            "align-items-center"
                        }, children: H6.Create(text: "Cell w/ Complex Tooltip")))),
                    tooltip: new LargeTooltip.Details
                    {
                        content = VStack.Create(
                            gap: 2,
                            children: new Children
                            {
                                H3.Create(text: "Complex Tooltip"),
                                P.Create(text: LoremIpsum)
                            })
                    },
                    secondaryTooltip: new LargeTooltip.Details
                    {
                        title = "Secondary Info",
                        content = P.Create(text: LoremIpsum)
                    },
                    anchor: Props.anchor,
                    showTip: Props.showTip);
            }

            [RishValueType]
            public struct ExampleProps
            {
                public TooltipAnchor anchor;
                public bool showTip;
            }
        }
    }
}