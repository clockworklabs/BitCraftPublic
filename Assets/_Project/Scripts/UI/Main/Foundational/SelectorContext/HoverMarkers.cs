using Motion;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class HoverMarkers : RishElement
    {
        protected override Element Render() => MotionDiv.Create(className: "absolute-fill", animate: new Target
        {
            top = -8,
            right = -8,
            bottom = -8,
            left = -8,
            transition = new Transition
            {
                // all = new TransitionDetails(EasySpring.T6B3)
                all = new TransitionDetails(Spring.Fast)
                {
                    repeat = new Repeat(-1)
                    {
                        loopType = LoopType.PingPong
                    }
                }
            }
        }, children: SelectionMarkers.Create());
    }
}