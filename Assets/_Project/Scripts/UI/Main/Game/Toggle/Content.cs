using Motion;
using RishUI;
using Roots;
using UnityEngine;
using UnityEngine.UIElements;
using Image = Roots.Image;

namespace BitCraft.UI.Randy
{
    public partial class Toggle
    {
        public partial class Content : RishElement<ContentProps>
        {
            protected override Element Render()
            {
                var on = Props.on;
                var pressed = Props.state == State.Pressed;
                var disabled = Props.state == State.Disabled;

                return Image.Create(
                    spriteAddress: "UI/toggle-track-stroke",
                    className: new ClassName
                    {
                        "toggle",
                        "themed",
                        on
                            ? "tint-wine--0"
                            : "tint-wine--2",
                        "pointer-detection"
                    },
                    children: new Children
                    {
                        MotionDiv.Create(
                            className: "absolute-fill",
                            initial: new Initial
                            {
                                opacity = false
                            },
                            animate: new Target
                            {
                                opacity = on ? 1 : 0,
                                transition = new Transition
                                {
                                    defaultTransition = Spring.Fast
                                }
                            },
                            children: Image.Create(
                                spriteAddress: "UI/toggle-track-fill",
                                className: new ClassName
                                {
                                    "absolute-fill",
                                    "themed",
                                    disabled
                                        ? "tint-azure--2"
                                        : "tint-azure"
                                })),
                        MotionDiv.Create(
                            className: new ClassName
                            {
                                "toggle-knob",
                                "position-absolute"
                            },
                            initial: new Initial
                            {
                                right = false,
                                left = false,
                                translate = false,
                                scale = false
                            },
                            animate: new Target
                            {
                                // right = on ? 12 : pressed ? 52 : 76,
                                // left = on ? pressed ? 52 : 76 : 12,
                                right = on || pressed ? 12 : 76,
                                left = !on || pressed ? 12 : 76,
                                transition = new Transition
                                {
                                    defaultTransition = Spring.Fast
                                }
                            },
                            children: Image.Create(
                                spriteAddress: "UI/toggle-handle",
                                className: new ClassName
                                {
                                    "absolute-fill",
                                    "themed",
                                    Props.on
                                        ? "tint-paper"
                                        : disabled
                                            ? "tint-azure--2"
                                            : "tint-azure"
                                }))
                    });
            }
        }

        [RishValueType]
        public struct ContentProps
        {
            public State state;
            public bool on;
        }
    }
}