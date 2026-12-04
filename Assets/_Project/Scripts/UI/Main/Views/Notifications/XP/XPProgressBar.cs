using System;
using BitCraft.Spacetime;
using Motion;
using RishUI;
using UnityEngine;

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
                AnimationId = DoMotion.Tween(GetValue, SetValue, Props.targetValue, duration: 2.5f, Ease.ExpoOut).OnComplete(SappyProps.OnExpiration);
            }
            void IPropsListener.PropsWillChange()
            {
                AnimationId.Stop();
            }

            protected override Element Render()
            {
                if (Props.type == Notification.Type.CompressedHUD) return Element.Null;

                var level = ExperienceStack.LevelForExperience(Mathf.FloorToInt(State.value));

                float v;
                if (level == ExperienceStack.MaxLevel)
                {
                    v = 1;
                }
                else
                {
                    var min = ExperienceStack.ExperienceForLevel(level);
                    var max = ExperienceStack.ExperienceForLevel(level + 1);

                    v = (State.value - min) / (max - min);
                }

                var vertical = Props.type != Notification.Type.NameTag;

                return ProgressBar.Create(
                    key: (ulong)level,
                    context: UIContext.HUD,
                    className: "flex-grow-1",
                    vertical: vertical,
                    steps: 4,
                    animationType: ProgressBar.AnimationType.None,
                    barStyle: ProgressBar.BarStyle.SmallRight, // (ignored if vertical)
                    color: vertical
                        ? ProgressBar.Color.Green
                        : ProgressBar.Color.Blue,
                    value: v);
            }

            private float GetValue() => State.value;
        }

        [RishValueType]
        public struct XPProgressBarProps
        {
            public Notification.Type type;
            public int startValue;
            public int targetValue;

            [IgnoreComparison]
            public Action onExpiration;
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