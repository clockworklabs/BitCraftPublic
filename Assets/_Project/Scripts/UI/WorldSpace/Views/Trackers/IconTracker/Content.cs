using RishUI;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class IconTracker
    {
        public partial class Content : RishElement<IconTrackerContentProps>
        {
            protected override Element Render()
            {
                var normalColor = $"text-{(Props.normalColor.IsEmpty ? "azure" : Props.normalColor.value)}";
                var hoveredColor = $"text-{(Props.hoveredColor.IsEmpty ? "sea" : Props.hoveredColor.value)}";
                var pressedColor = $"text-{(Props.pressedColor.IsEmpty ? "indigo" : Props.pressedColor.value)}";

                return Icon.Create(
                    className: Props.state switch
                    {
                        MapTrackerState.Normal => normalColor,
                        MapTrackerState.Hovered => hoveredColor,
                        MapTrackerState.Pressed => pressedColor
                    },
                    size: Props.mini ? 1 : 3,
                    symbol: Props.icon,
                    showOutline: true,
                    outlineClassName: "text-white",
                    showThickOutline: true,
                    thickOutlineClassName: pressedColor);
            }
        }

        [RishValueType]
        public struct IconTrackerContentProps
        {
            public MapTrackerState state;
            public bool mini;
            public RishString icon;
            public RishString normalColor;
            public RishString hoveredColor;
            public RishString pressedColor;
        }
    }
}