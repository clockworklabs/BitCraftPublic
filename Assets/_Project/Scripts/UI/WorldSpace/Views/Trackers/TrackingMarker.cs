using RishUI;
using Roots;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class TrackingMarker : RishElement<TrackingMarkerProps>
    {
        protected override Element Render()
        {
            var chevron = Props.showChevron
                ? Div.Create(
                    className: new ClassName
                    {
                        "tracker-chevron",
                        "justify-content-center",
                        "align-items-center"
                    },
                    children: new Children
                    {
                        Image.Create(
                            className: new ClassName
                            {
                                "position-absolute",
                                Props.questTracking ? "tint-mud" : "tint-indigo"
                            },
                            spriteAddress: "UI/map-marker-world-chevron-stroke-outer"),
                        Image.Create(
                            className: "position-absolute",
                            spriteAddress: "UI/map-marker-world-chevron-stroke-inner"),
                        Image.Create(
                            className: new ClassName
                            {
                                "position-absolute",
                                Props.questTracking ? "tint-yellow" : "tint-azure"
                            },
                            spriteAddress: "UI/map-marker-world-chevron-fill")
                    })
                : Element.Null;

            return VStack.Create(
                className: "align-items-center",
                children: new Children
                {
                    Props.content,
                    Props.showBrackets ? InScreenTracking.Create() : Element.Null,
                    chevron
                });
        }
    }

    [RishValueType]
    public struct TrackingMarkerProps
    {
        public Element content;
        public bool questTracking;
        public bool showBrackets;
        public bool showChevron;
    }
}