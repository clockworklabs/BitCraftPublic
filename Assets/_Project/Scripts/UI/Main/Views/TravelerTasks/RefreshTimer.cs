using BitCraft.Spacetime;
using Motion;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class TravelerTasksModal
    {
        public partial class RefreshTimer : RishElement<NoProps, RefreshTimerState>, IMountingListener
        {
            private TweenAnimationId<int> TimerId { get; set; }

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.TravelerTaskLoopTimer.OnInsert += OnTravelerTaskLoopInsert;

                Setup(TravelerTaskState.SecondsLeft());
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.TravelerTaskLoopTimer.OnInsert -= OnTravelerTaskLoopInsert;

                TimerId.Stop();
            }

            protected override Element Render() => HStack.Create(
                gap: 2,
                children: new Children
                {
                    H5.Create(className: "alpha-50", text: "Refreshes in"),
                    H5.Create(text: TimeFormat.Short(State.secondsLeft, false, false, 0))
                });

            private void OnTravelerTaskLoopInsert(EventContext ctx, TravelerTaskLoopTimer insertedValue) => Setup(insertedValue.ScheduledAt.SecondsLeft());

            private void Setup(float secondsLeft)
            {
                SetSecondsLeft(Mathf.FloorToInt(secondsLeft));

                TimerId.Stop();
                if (secondsLeft > 0)
                {
                    TimerId = DoMotion.Tween(GetSecondsLeft, SetSecondsLeft, 0, secondsLeft).SetEase(Ease.Linear);
                }
            }

            private int GetSecondsLeft() => State.secondsLeft;
        }

        [RishValueType]
        public struct RefreshTimerState
        {
            public int secondsLeft;
        }
    }
}