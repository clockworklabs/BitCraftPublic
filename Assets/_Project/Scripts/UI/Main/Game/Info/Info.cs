using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class Info : RishElement<InfoProps>
    {
        public enum TooltipSide { Top, Right, Bottom, Left }

        protected override Element Render() => SmallTooltip.Create(
            content: Square.Create(
                className: new ClassName
                {
                    "info",
                    Props.context == UIContext.Modal
                        ? new ClassName
                        {
                            "themed",
                            "tint-azure--20",
                            "text-azure",
                        }
                        : new ClassName
                        {
                            "tint-white--20",
                            "text-white",
                        },
                    "pointer-detection",
                    "align-items-center",
                    "justify-content-center"
                },
                radius: 3,
                outline: true,
                children: Icon.Create(size: 2, symbol: BasicIcons.Question)),
            tooltipContent: Props.tooltipContent,
            anchor: SideToAnchor(Props.side),
            showTip: true);

        private static TooltipAnchor SideToAnchor(TooltipSide side) => side switch
        {
            TooltipSide.Top => TooltipAnchor.Top,
            TooltipSide.Right => TooltipAnchor.RightMiddle,
            TooltipSide.Bottom => TooltipAnchor.Bottom,
            TooltipSide.Left => TooltipAnchor.LeftMiddle
        };
    }

    [RishValueType]
    public struct InfoProps
    {
        public UIContext context;
        public Element tooltipContent;
        public Info.TooltipSide side;
    }
}