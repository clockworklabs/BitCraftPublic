using RishUI;
using Roots;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class TrackingMarkerIcon : RishElement<TrackingMarkerIconProps>
    {
        protected override Element Render() => Div.Create(children: new Children
        {
            Props.questTracking
                ? Image.Create(
                    className: new ClassName
                    {
                        "tracker-quest-pattern",
                        "position-absolute",
                        "tint-white--30"
                    },
                    spriteAddress: "UI/map-marker-tracking-quest-pattern"
                )
                : Element.Null,
            Icon.Create(
                className: Props.state switch
                {
                    MapTrackerState.Hovered => Props.questTracking ? "text-mustard" : "text-sea",
                    MapTrackerState.Pressed => Props.questTracking ? "text-mud" : "text-indigo",
                    MapTrackerState.Disabled => Props.questTracking ? "text-yellow--30" : "text-azure--30",
                    _ => Props.questTracking ? "text-yellow" : "text-azure"
                },
                size: 2,
                symbol: Props.questTracking ? BasicIcons.Scroll : Props.symbol.value,
                showOutline: true,
                outlineClassName: Props.state == MapTrackerState.Disabled ? "text-white--30" : "text-white",
                showThickOutline: true,
                thickOutlineClassName: (Props.questTracking, Props.state) switch
                {
                    (true, MapTrackerState.Disabled) => "text-mud--30",
                    (false, MapTrackerState.Disabled) => "text-indigo--3",
                    (true, _) => "text-mud",
                    (false, _) => "text-indigo"
                })
        });
    }

    [RishValueType]
    public struct TrackingMarkerIconProps
    {
        public RishString symbol;
        public bool questTracking;
        public MapTrackerState state;
    }
}