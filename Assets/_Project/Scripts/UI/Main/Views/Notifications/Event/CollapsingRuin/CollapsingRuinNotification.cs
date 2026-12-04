using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class CollapsingRuinNotification : RishElement<NoProps, CollapsingRuinNotificationState>, IMountingListener
    {
        void IMountingListener.ElementDidMount()
        {
            GameInitializer.OnLoadingScreenEnd += Setup;
            Dimensions.OnDimensionCollapseTimerStart += Setup;

            Setup();
        }

        void IMountingListener.ElementWillUnmount()
        {
            GameInitializer.OnLoadingScreenEnd -= Setup;
            Dimensions.OnDimensionCollapseTimerStart -= Setup;
        }

        protected override Element Render()
        {
            if (State.startTime <= 0 || State.duration <= 0) return Element.Null;

            return AbstractEventNotification.Create(
                icon: BasicIcons.RuinsClosed,
                children: new Children
                {
                    H4.Create(text: "Ruins Collapsing"),
                    CollapsingTimer.Create(startTime: State.startTime, duration: State.duration, onCompletion: ResetState), // TODO: Use TimerProgressBar
                    P.Create(text: "Find your way back to the entrance and escape from the ruins!")
                });
        }

        private void Setup()
        {
            long startTime = 0, duration = 0;

            var curDimension = Dimensions.CurrentDimension;
            if (curDimension != null)
            {
                var interiorAttributes = InteriorNetworkDesc.GetFromInteriorInstanceId(curDimension.InteriorInstanceId);
                if (interiorAttributes != null)
                {
                    var collapseTimestamp = curDimension.CollapseTimestamp;
                    if (collapseTimestamp > (ulong)ServerTime.CurrentTime)
                    {
                        duration = interiorAttributes.TriggerCollapseTime;
                        startTime = (long)(collapseTimestamp / 1000) - interiorAttributes.TriggerCollapseTime;
                    }
                }
            }

            SetStartTime(startTime);
            SetDuration(duration);
        }
    }

    [RishValueType]
    public struct CollapsingRuinNotificationState
    {
        public long startTime;
        public long duration;
    }
}