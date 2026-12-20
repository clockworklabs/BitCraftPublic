using RishUI;
using Roots;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class InScreenTracking
    {
        public partial class Marker : RishElement<MarkerProps>
        {
            public enum Side { Top, Right, Bottom, Left }

            protected override Element Render() => Image.Create(
                className: new ClassName
                {
                    Props.mini
                        ? "tracking-marker-mini"
                        : "tracking-marker",
                    Props.side switch
                    {
                        Side.Top => "top",
                        Side.Right => "right",
                        Side.Bottom => "bottom",
                        Side.Left => "left",
                        _ => null
                    },
                    "tint-indigo"
                },
                spriteAddress: Props.mini
                    ? "UI/map-marker-mini-tracking-container-stroke-outer"
                    : "UI/map-marker-tracking-container-stroke-outer",
                children: Image.Create(
                    className: new ClassName
                    {
                        "absolute-fill",
                        "tint-white"
                    },
                    spriteAddress: Props.mini
                        ? "UI/map-marker-mini-tracking-container-stroke-inner"
                        : "UI/map-marker-tracking-container-stroke-inner",
                    children: Image.Create(
                        className: new ClassName
                        {
                            "absolute-fill",
                            "tint-yellow"
                        },
                        spriteAddress: Props.mini
                            ? "UI/map-marker-mini-tracking-fill"
                            : "UI/map-marker-tracking-fill")));
        }

        [RishValueType]
        public struct MarkerProps
        {
            public Marker.Side side;
            public bool mini;
        }
    }
}