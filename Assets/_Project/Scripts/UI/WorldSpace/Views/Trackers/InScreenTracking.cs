using Motion;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class InScreenTracking : RishElement<InScreenTrackingProps>
    {
        protected override Element Render() => MotionDiv.Create(
            className: new ClassName
            {
                "absolute-fill",
                "pointer-none"
            },
            initial: new Initial { margin = 0 },
            animate: new Target
            {
                margin = -16,
                transition = new Transition
                {
                    margin = new TransitionDetails(Spring.Fast)
                    {
                        repeat = new Repeat { count = -1, loopType = LoopType.PingPong }
                    }
                }
            },
            children: new Children
            {
                Marker.Create(side: Marker.Side.Top, mini: Props.mini),
                Marker.Create(side: Marker.Side.Right, mini: Props.mini),
                Marker.Create(side: Marker.Side.Bottom, mini: Props.mini),
                Marker.Create(side: Marker.Side.Left, mini: Props.mini)
            });
    }

    [RishValueType]
    public struct InScreenTrackingProps
    {
        public bool mini;
    }
}