using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class RegionTravelEventNotification
    {
        public partial class Countdown : RishElement
        {
            protected override Element Render() => TimerBar.Create(className: "event-progress-bar", startTimeMs: ServerTime.CurrentTime, duration: RegionTravelState.PreparationRemainingTime);
        }
    }
}