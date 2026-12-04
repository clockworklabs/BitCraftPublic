using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class KeyboardControl : RishElement<KeyboardControlProps>
    {
        protected override Element Render()
        {
            var longKey = Props.keyCode is KeyCode.Tab or KeyCode.CapsLock or KeyCode.LeftShift or KeyCode.RightShift or KeyCode.Return or KeyCode.Backspace or KeyCode.Space;

            // to highlight if user is pressing during onboarding
            var glow = Props.state == KeyboardControlProps.State.Highlighted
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
                        spriteAddress: $"UI/onboarding-{(longKey ? "bar" : "key")}-glow"))
                : Element.Null;
            var keycap = Image.Create(key: 2,
                className: "absolute-fill",
                style: new Style
                {
                    opacity = Props.alpha > 0 ? Props.alpha : 1
                },
                spriteAddress: $"UI/onboarding-{(longKey ? "bar" : "key")}");

            var label = BasicIcons.TryFrom(Props.keyCode, out var unicode)
                ? Icon.Create(
                    className: "text-azure",
                    style: new Style
                    {
                        opacity = Props.alpha > 0 ? Props.alpha : 1
                    },
                    size: 2,
                    symbol: unicode)
                : H6.Create(
                    className: "text-azure",
                    style: new Style
                    {
                        opacity = Props.alpha > 0 ? Props.alpha : 1
                    },
                    text: Props.keyCode.ToString(),
                    enableRichText: true);

            return MotionDiv.Create(
                className: new ClassName {
                    "keycap",
                    longKey ? "keycap-long" : string.Empty,
                    "align-items-center",
                    "justify-content-center"
                },
                initial: new Initial
                {
                    opacity = 0
                },
                animate: new Target
                {
                    opacity = Props.state == KeyboardControlProps.State.Disabled ? 0.3f : 1
                },
                exit: new Target
                {
                    opacity = 0
                },
                children: new Children {
                    glow,
                    keycap,
                    label
                });
        }

        public partial class WASDGroup : RishElement<WASDGroupProps>
        {
            public enum Mode { ArrowKeys, WASD }

            protected override Element Render()
            {
                var w = KeyboardControl.Create(
                    keyCode: Props.mode == Mode.ArrowKeys ? KeyCode.UpArrow : KeyCode.W,
                    alpha: Props.alpha,
                    state: Props.state);
                var a = KeyboardControl.Create(
                    keyCode: Props.mode == Mode.ArrowKeys ? KeyCode.LeftArrow : KeyCode.A,
                    alpha: Props.alpha,
                    state: Props.state);
                var s = KeyboardControl.Create(
                    keyCode: Props.mode == Mode.ArrowKeys ? KeyCode.DownArrow : KeyCode.S,
                    alpha: Props.alpha,
                    state: Props.state);
                var d = KeyboardControl.Create(
                    keyCode: Props.mode == Mode.ArrowKeys ? KeyCode.RightArrow : KeyCode.D,
                    alpha: Props.alpha,
                    state: Props.state);

                return VStack.Create(
                    className: "align-items-center",
                    gap: 1,
                    children: new Children
                    {
                        w,
                        HStack.Create(
                            gap: 1,
                            children: new Children {
                                a,
                                s,
                                d
                            })
                    });
            }
        }

        [RishValueType]
        public struct WASDGroupProps
        {
            public KeyboardControlProps.State state;
            public WASDGroup.Mode mode;
            public float alpha;
        }
    }

    [RishValueType]
    public struct KeyboardControlProps
    {
        public enum State { Normal, Highlighted, Disabled }

        public KeyCode keyCode;
        public State state;

        public float alpha;
    }
}