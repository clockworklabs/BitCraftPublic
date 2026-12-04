using System;
using Motion;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class TimerBar : RishElement<TimerBarProps, TimerBarState>, IPropsListener
    {
        private TweenAnimationId<float> TimerId { get; set; }

        void IPropsListener.PropsDidChange()
        {
            var elapsed = (ServerTime.CurrentTime - Props.startTimeMs) / 1000f;
            var total = Props.duration;
            var remaining = Mathf.Max(total - elapsed, 0);

            TimerId.Stop();
            if (Mathf.Approximately(remaining, 0))
            {
                SetRemaining(0);
            }
            else
            {
                SetRemaining(remaining);

                TimerId = DoMotion.Tween(GetRemaining, SetRemaining, 0, remaining, Ease.Linear).OnComplete(OnComplete);
            }
        }
        void IPropsListener.PropsWillChange()
        {
            TimerId.Stop();
        }

        protected override Element Render()
        {
            var done = State.remaining <= 0 || Mathf.Approximately(State.remaining, 0f);

            var value = State.remaining / Props.duration;

            return ProgressBar.Create(
                context: Props.context,
                name: Props.attributes.name,
                className: Props.attributes.className,
                style: Props.attributes.style,
                value: Props.grow ? 1 - value : value,
                label: TimeFormat.Short(State.remaining),
                color: done && Props.grow ? ProgressBar.Color.Green : Props.paused ? ProgressBar.Color.Gray : Props.color ?? ProgressBar.Color.Yellow,
                steps: Props.steps);
        }

        private float GetRemaining() => State.remaining;

        private void OnComplete() => Props.onDone?.Invoke();
    }

    [RishValueType]
    public struct TimerBarProps
    {
        public UIContext context;

        /// <summary>
        /// TimerBar is still a Game Element. We should only use the attributes for width when necessary.
        /// </summary>
        [Expand]
        public VisualAttributes attributes;

        public ProgressBar.Color? color;

        public long startTimeMs;
        public float duration;

        public bool grow;

        public int steps;

        public bool paused;

        [IgnoreComparison]
        public Action onDone;
    }

    [RishValueType]
    public struct TimerBarState
    {
        public float remaining;
    }
}