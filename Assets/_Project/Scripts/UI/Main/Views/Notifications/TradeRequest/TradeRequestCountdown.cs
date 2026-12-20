using Motion;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class TradeRequests
    {
        public partial class TradeRequestCountdown : RishElement<NoProps, TradeRequestCountdownState>, IMountingListener
        {
            private TweenAnimationId<float> CountdownId { get; set; }

            void IMountingListener.ElementDidMount()
            {
                CountdownId.Stop();
                CountdownId = DoMotion.Tween(GetSecondsLeft, SetSecondsLeft, 0, GetSecondsLeft(), Ease.Linear);
            }
            void IMountingListener.ElementWillUnmount()
            {
                CountdownId.Stop();
            }

            protected override Element Render() => P.Create(text: $"{{0}} to respond|~{TimeFormat.Short(State.secondsLeft)}");

            private float GetSecondsLeft() => State.secondsLeft;
        }

        [RishValueType]
        public struct TradeRequestCountdownState
        {
            public float secondsLeft;

            [Default]
            private static TradeRequestCountdownState Default => new()
            {
                secondsLeft = 45
            };
        }
    }
}