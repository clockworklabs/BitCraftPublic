using System;
using Motion;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class MinimapArea
    {
        public partial class Clock : RishElement<NoProps, ClockState>, IMountingListener
        {
            private CountdownId TickCountdown { get; set; }

            void IMountingListener.ElementDidMount()
            {
                UserPrefs.MilitaryTime.ValueSaved += SappyState.SetMilitaryTime;
                UpdateTime();
            }

            void IMountingListener.ElementWillUnmount()
            {
                UserPrefs.MilitaryTime.ValueSaved -= SappyState.SetMilitaryTime;
                TickCountdown.Stop();
            }

            protected override Element Render() => AbstractButton.Create(
                action: Sappy.ToggleMilitaryTime,
                normal: H5.Create(className: "pointer-detection", text: $"{{0}}:{{1}}{{2}}|~{(State.militaryTime ? State.hours : State.hours > 12 ? State.hours - 12 : State.hours <= 0 ? 0 : State.hours):00}|~{State.minutes:00}|~{(State.militaryTime ? null : State.hours >= 12 ? "PM" : "AM")}"));

            [SapTarget]
            private void ToggleMilitaryTime()
            {
                UserPrefs.MilitaryTime.TargetValue = !UserPrefs.MilitaryTime.TargetValue;
                UserPrefs.MilitaryTime.Apply();
                UserPrefs.MilitaryTime.Save();
            }

            [SapTarget]
            private void UpdateTime()
            {
                TickCountdown.Stop();

                var now = DateTime.Now;

                TickCountdown = DoMotion.Countdown(60 - (now.Second + now.Millisecond * 0.001f), Sappy.UpdateTime);

                SetHours(now.Hour);
                SetMinutes(now.Minute);
            }
        }

        [RishValueType]
        public struct ClockState
        {
            public int hours;
            public int minutes;
            public bool militaryTime;

            [Default]
            private static ClockState Default => new() { militaryTime = UserPrefs.MilitaryTime.Value };
        }
    }
}