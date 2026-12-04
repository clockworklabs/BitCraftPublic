using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class VScrollView : RishElement<VScrollViewProps>
    {
        public enum ScrollBarSide { Right, Left, Hidden }

        protected override Element Render() => ScrollView.Create(
            context: Props.context,
            name: Props.attributes.name,
            className: Props.attributes.className,
            style: Props.attributes.style,
            direction: ScrollView.Direction.Vertical,
            scrollBarPosition: Props.scrollBarSide switch
            {
                ScrollBarSide.Right => ScrollView.ScrollBarPosition.Default,
                ScrollBarSide.Left => ScrollView.ScrollBarPosition.Left,
                ScrollBarSide.Hidden => ScrollView.ScrollBarPosition.Hidden
            },
            gap: Props.gap,
            showOverflow: Props.showOverflow,
            elementsSize: Props.elementsSize,
            alwaysMountedIndices: Props.alwaysMountedIndices,
            position: Props.position,
            children: Props.children,
            inverted: Props.inverted,
            scrollBarOverlapsContent: Props.scrollBarOverlapsContent,
            onPosition: SappyProps.OnPosition);
    }

    [RishValueType]
    public struct VScrollViewProps
    {
        [Expand]
        public VisualAttributes attributes;

        public UIContext context;
        public VScrollView.ScrollBarSide scrollBarSide;

        public Spacer gap;
        public bool showOverflow;
        public Children children;
        public bool inverted;
        public RishList<int> alwaysMountedIndices;
        public float? position;

        public float? elementsSize;

        public bool scrollBarOverlapsContent;

        public Action<float> onPosition;
    }
}