using Motion;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class XPNotifications
    {
        public partial class XPProgressBar : RishElement<XPProgressBarProps, XPProgressBarState>, IPropsListener
        {
            private TweenAnimationId<float> AnimationId { get; set; }

            void IPropsListener.PropsDidChange()
            {
                if (State.value < 0)
                {
                    SetValue(Props.startValue);
                }

                AnimationId.Stop();
                AnimationId = DoMotion.Tween(GetValue, SetValue, Props.targetValue, duration: DisplaySeconds, Ease.ExpoOut);
            }
            void IPropsListener.PropsWillChange()
            {
                AnimationId.Stop();
            }

            protected override Element Render()
            {
                if (Props.type == Notification.Type.CompressedHUD) return Element.Null;

                var vertical = Props.type != Notification.Type.NameTag;

                return ProgressBar.Create(
                    context: UIContext.HUD,
                    className: "flex-grow-1",
                    vertical: vertical,
                    steps: 4,
                    animationType: ProgressBar.AnimationType.None,
                    barStyle: ProgressBar.BarStyle.SmallRight, // (ignored if vertical)
                    color: vertical
                        ? ProgressBar.Color.Green
                        : ProgressBar.Color.Blue,
                    value: State.value);
            }

            private float GetValue() => State.value;
        }

        [RishValueType]
        public struct XPProgressBarProps
        {
            public Notification.Type type;
            public float startValue;
            public float targetValue;
        }

        [RishValueType]
        public struct XPProgressBarState
        {
            public float value;

            [Default]
            private static XPProgressBarState Default => new()
            {
                value = -1
            };
        }
    }
}