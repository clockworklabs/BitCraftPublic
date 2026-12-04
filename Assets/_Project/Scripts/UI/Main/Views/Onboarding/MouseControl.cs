using Motion;
using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class MouseControl : RishElement<MouseControlProps>
    {
        protected override Element Render()
        {
            var glow = Props.state == MouseControlProps.State.Highlighted
                ? MotionDiv.Create(key: 1,
                    className: "absolute-fill",
                    initial: new Initial
                    {
                        opacity = 0
                    },
                    animate: new Target
                    {
                        opacity = 1
                    },
                    exit: new Target
                    {
                        opacity = 0
                    },
                    children: Image.Create(
                        className: "absolute-fill",
                        spriteAddress: "UI/onboarding-mouse-glow"))
                : Element.Null;
            var mouse = Image.Create(key: 2,
                className: "absolute-fill",
                style: new Style
                {
                    opacity = Props.alpha > 0 ? Props.alpha : 1
                },
                spriteAddress: "UI/onboarding-mouse");

            var highlight = Props.input != MouseControlProps.Input.None
                ? MotionDiv.Create(key: 3,
                    className: "absolute-fill",
                    initial: new Initial
                    {
                        opacity = Props.animated ? 1 : false
                    },
                    animate: new Target
                    {
                        opacity = Props.animated ? 0 : 1,
                        transition = new Transition
                        {
                            tween = new Tween
                            {
                                ease = Ease.Expo,
                                duration = 0.25f
                            },
                            repeat = new Repeat
                            {
                                loopType = LoopType.PingPong,
                                interval = 2,
                                intervalDelay = Props.hold ? 2 : 0.4f,
                                count = -1
                            }
                        }
                    },
                    children: Image.Create(
                        className: new ClassName
                        {
                            "absolute-fill",
                            "tint-mustard"
                        },
                        style: new Style
                        {
                            opacity = Props.alpha > 0f ? Props.alpha : 1f
                        },
                        spriteAddress: $"UI/onboarding-mouse-{Props.input switch { MouseControlProps.Input.LeftClick => "left", MouseControlProps.Input.RightClick => "right", MouseControlProps.Input.MiddleClick => "middle", MouseControlProps.Input.Scroll => "scroll", _ => throw new UnityException("Input type not supported") }}"))
                : Element.Null;

            return MotionDiv.Create(
                className: "mouse",
                initial: new Initial
                {
                    opacity = 0
                },
                animate: new Target
                {
                    opacity = Props.state == MouseControlProps.State.Disabled ? 0.3f : 1
                },
                exit: new Target
                {
                    opacity = 0
                },
                children: new Children {
                    glow,
                    mouse,
                    highlight
                });
        }
    }

    [RishValueType]
    public struct MouseControlProps
    {
        public enum State { Normal, Highlighted, Disabled }
        public enum Input { None, LeftClick, RightClick, MiddleClick, Scroll }

        public Input input;
        public State state;

        public float alpha;
        public bool animated;
        public bool hold;
    }
}