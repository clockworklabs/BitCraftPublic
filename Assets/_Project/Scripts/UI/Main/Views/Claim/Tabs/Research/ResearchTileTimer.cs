using Motion;
using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class ClaimResearchTab
    {
        public partial class ResearchTileTimer : RishElement<ResearchingTileTimerProps, ResearchingTileTimerState>, IMountingListener, IPropsListener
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

                var duration = Props.duration;
                if (duration <= 0)
                {
                    return;
                }

                var elapsed = ServerTime.CurrentTime / 1000 - (long)Props.startTime;
                var remainingDuration = Mathf.Max(Props.duration - elapsed, 0);
                SetRemainingDuration(remainingDuration);

                TimerId = DoMotion.Tween(GetRemainingDuration, SetRemainingDuration, 0, remainingDuration, Ease.Linear);
            }

            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => Div.Create(
                className: "absolute-fill",
                children: new Children
                {
                    Square.Create(
                        radius: 2,
                        className: new ClassName { "absolute-fill", "themed", "tint-azure--8" }),
                    H6.Create(
                        className: new ClassName { "absolute-fill", "themed", "text-white", "text-middle-center" },
                        text: TimeFormat.Short(State.remainingDuration))
                });

            private float GetRemainingDuration() => State.remainingDuration;
        }

        [RishValueType]
        public struct ResearchingTileTimerProps
        {
            public ulong startTime;
            public long duration;
        }

        [RishValueType]
        public struct ResearchingTileTimerState
        {
            public float remainingDuration;
        }
    }
}