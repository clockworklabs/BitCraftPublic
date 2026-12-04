using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class HScrollView : RishElement<HScrollViewProps>
    {
        public enum ScrollBarSide { Bottom, Hidden }

        protected override Element Render() => ScrollView.Create(
            context: Props.context,
            name: Props.attributes.name,
            className: Props.attributes.className,
            style: Props.attributes.style,
            direction: ScrollView.Direction.Horizontal,
            scrollBarPosition: Props.scrollBarSide switch
            {
                ScrollBarSide.Bottom => ScrollView.ScrollBarPosition.Default,
                ScrollBarSide.Hidden => ScrollView.ScrollBarPosition.Hidden
            },
            gap: Props.gap,
            showOverflow: Props.showOverflow,
            elementsSize: Props.elementsSize,
            children: Props.children,
            position: Props.position,
            scrollBarOverlapsContent: Props.scrollBarOverlapsContent,
            onPosition: SappyProps.OnPosition);
    }

    [RishValueType]
    public struct HScrollViewProps
    {
        public UIContext context;

        [Expand]
        public VisualAttributes attributes;

        public HScrollView.ScrollBarSide scrollBarSide;

        public Spacer gap;
        public bool showOverflow;
        public Children children;
        public float? position;

        public float? elementsSize;

        public bool scrollBarOverlapsContent;

        public Action<float> onPosition;
    }
}