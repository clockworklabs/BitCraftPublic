using System;
using Motion;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class CollapsingRuinNotification
    {
        public partial class CollapsingTimer : RishElement<CollapsingTimerProps, CollapsingTimerState>, IMountingListener, IPropsListener
        {
            private TweenAnimationId<float> TimerId { get; set; }

            void IMountingListener.ElementDidMount() { }
            void IMountingListener.ElementWillUnmount()
            {
                TimerId.Stop();
            }

            void IPropsListener.PropsDidChange()
            {
                TimerId.Stop();

                var elapsed = (ServerTime.CurrentTime - 1000 * Props.startTime) / 1000f;
                var remainingDuration = Mathf.Max(Props.duration - elapsed, 0);
                SetRemainingDuration(remainingDuration);

                TimerId = DoMotion.Tween(GetRemainingDuration, SetRemainingDuration, 0, remainingDuration, Ease.Linear)
                                   .OnComplete(OnTimerCompleted);
            }
            void IPropsListener.PropsWillChange() { }

            // TODO: Use TimerProgressBar
            protected override Element Render() => ProgressBar.Create(
                className: "event-progress-bar",
                context: UIContext.HUD,
                label: TimeFormat.Short(State.remainingDuration),
                value: State.remainingDuration / Props.duration,
                color: ProgressBar.Color.Yellow);

            private float GetRemainingDuration() => State.remainingDuration;

            private void OnTimerCompleted() => Props.onCompletion?.Invoke();
        }

        [RishValueType]
        public struct CollapsingTimerProps
        {
            public long startTime;
            public long duration;

            [IgnoreComparison]
            public Action onCompletion;
        }

        [RishValueType]
        public struct CollapsingTimerState
        {
            public float remainingDuration;
        }
    }
}