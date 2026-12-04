using RishUI;
using Roots;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class CircularTracker
    {
        public partial class Content : RishElement<ContentProps>
        {
            protected override Element Render()
            {
                var isMini = Props.icon.IsEmpty;

                var normalColor = Props.normalColor.IsEmpty ? "azure" : Props.normalColor.value;
                var hoveredColor = Props.hoveredColor.IsEmpty ? "sea" : Props.hoveredColor.value;
                var pressedColor = Props.pressedColor.IsEmpty ? "indigo" : Props.pressedColor.value;

                var isDisabled = Props.state == MapTrackerState.Disabled;

                return Div.Create(
                    className: new ClassName
                    {
                        isMini
                            ? "mini-circular-tracker"
                            : "circular-tracker",
                        $"bg-{pressedColor}",
                        "rounded-circle",
                        Props.pip ? "pip-tracker" : null
                    },
                    children: Div.Create(
                        className: new ClassName
                        {
                            "flex-grow-1",
                            "m-h1",
                            "bg-white",
                            "rounded-circle"
                        },
                        children: Div.Create(
                            className: new ClassName
                            {
                                "flex-grow-1",
                                "m-h1",
                                Props.state switch
                                {
                                    MapTrackerState.Hovered => $"bg-{hoveredColor}",
                                    MapTrackerState.Pressed => $"bg-{pressedColor}",
                                    _ => $"bg-{normalColor}",
                                },
                                "rounded-circle",
                                "align-items-center",
                                "justify-content-center"
                            },
                            children: isMini
                                ? Element.Null
                                : Icon.Create(
                                    className: isDisabled
                                        ? "text-white--30"
                                        : "text-white",
                                    size: 2,
                                    symbol: Props.icon,
                                    showOutline: true,
                                    outlineClassName: isDisabled
                                        ? $"text-{pressedColor}--30"
                                        : $"text-{pressedColor}"))));
            }
        }

        [RishValueType]
        public struct ContentProps
        {
            public MapTrackerState state;
            public RishString icon;
            public RishString normalColor;
            public RishString hoveredColor;
            public RishString pressedColor;
            public bool pip;
        }
    }
}