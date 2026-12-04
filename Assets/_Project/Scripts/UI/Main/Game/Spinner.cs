using Motion;
using RishUI;
using Roots;
using UnityEngine.UIElements;
using Repeat = Roots.Repeat;

namespace BitCraft.UI.Randy
{
    public partial class Spinner : RishElement<SpinnerProps>
    {
        protected override Element Render() => Div.Create(
            className: new ClassName {
                "flex-grow-1",
                "align-items-center",
                "justify-content-center"
            },
            children: new Children
            {
                MotionDiv.Create(
                    initial: new Initial
                    {
                        rotate = 0,
                        translate = new Translate(0, 0)
                    },
                    animate: new Target
                    {
                        rotate = 360,
                        translate = new Translate(0, -15),
                        transition = new Transition
                        {
                            rotate = new TransitionDetails(new Tween
                            {
                                duration = 0.5f,
                                ease = Ease.Sine
                            })
                            {
                                delay = 1.8f,
                                repeat = new Repeat
                                {
                                    count = -1,
                                    loopType = LoopType.Restart,
                                    interval = 1,
                                    intervalDelay = 1.8f
                                }
                            },
                            translate = new TransitionDetails(new Tween
                            {
                                duration = 1.8f / 6,
                                ease = Ease.Sine
                            })
                            {
                                repeat = new Repeat
                                {
                                    count = -1,
                                    loopType = LoopType.PingPong,
                                    interval = 6,
                                    intervalDelay = 0.5f
                                }
                            }
                        },
                    },
                    children: Icon.Create(size: 6, symbol: SimplifiedIcons.Items)),
                H5.Create(className: new ClassName { "text-center", "mt-3" }, text: Props.text)
            }
        );
    }

    [RishValueType]
    public struct SpinnerProps
    {
        public string text;
    }
}