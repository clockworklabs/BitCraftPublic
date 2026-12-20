using System;
using BitCraft.Spacetime;
using Motion;
using RishUI;
using Roots;
using Sappy;
using UnityEngine;
using Image = Roots.Image;

namespace BitCraft.UI.Randy
{
    public partial class MinimapArea
    {
        private partial class DayNightIndicator : RishElement<NoProps, DayNightIndicatorState>, IMountingListener
        {
            private TweenAnimationId<int> Countdown { get; set; }

            void IMountingListener.ElementDidMount()
            {
                UpdateValues();
            }
            void IMountingListener.ElementWillUnmount()
            {
                Countdown.Stop();
            }

            protected override Element Render() => SimpleTooltip.Create(
                text: $"{{0}} until {{1}}|~{TimeFormat.Short(State.secondsLeft)}|~{(State.isSunAboveHorizon ? "sunset" : "sunrise")}",
                anchor: TooltipAnchor.LeftMiddle,
                content: Div.Create(
                    className: new ClassName
                    {
                        "minimap-complication",
                        "justify-content-center",
                        "align-items-center",
                        "rounded-circle",
                        "bg-wine--30",
                        "overflow-hidden",
                        "pointer-detection"
                    },
                    children: new Children
                    {
                        Div.Create(
                            className: new ClassName
                            {
                                "absolute-fill",
                                "left-0",
                                "right-0",
                                "top-00",
                                "bottom-50",
                                "mb-h1",
                                "text-middle-center",
                                "overflow-hidden"
                            },
                            children: Div.Create(
                                className: new ClassName
                                {
                                    "minimap-complication",
                                    "position-absolute",
                                    "top-0",
                                    "left-0"
                                },
                                children: Image.Create(
                                    className: "absolute-fill",
                                    style: new Style
                                    {
                                        rotate = State.isSunAboveHorizon
                                            ? (1 - State.secondsLeft / State.daySeconds) * 180
                                            : (2 - State.secondsLeft / State.nighttimeSeconds) * 180,
                                    },
                                    spriteAddress: "UI/map-minimap-timeofday-sunmoon"))),
                        H6.Create(
                            className: new ClassName
                            {
                                "absolute-fill",
                                "left-0",
                                "right-0",
                                "top-50",
                                "bottom-0",
                                "text-middle-center"
                            },
                            text: TimeFormat.Short(State.secondsLeft)),
                        Image.Create(
                            className: new ClassName
                            {
                                "absolute-fill",
                                "tint-white--30"
                            },
                            spriteAddress: "UI/map-minimap-timeofday-stroke")
                    }));

            [SapTarget]
            private void UpdateValues()
            {
                var time = DayNightCycle.TimeOfDay;
                
                bool isSunAboveHorizon;
                int secondsLeft;
                if (DayNightCycle.IsDay)
                {
                    isSunAboveHorizon = true;
                    secondsLeft = Mathf.RoundToInt(State.daytimeSeconds - time);
                }
                else
                {
                    isSunAboveHorizon = false;
                    secondsLeft = Mathf.RoundToInt(State.daySeconds - time);
                }
                
                SetIsSunAboveHorizon(isSunAboveHorizon);
                SetSecondsLeft(secondsLeft);
                
                Countdown.Stop();
                Countdown = DoMotion.Tween(Sappy.GetSecondsLeft, SappyState.SetSecondsLeft, 0, secondsLeft, Ease.Linear).OnComplete(Sappy.UpdateValues);
            }
            
            [SapTarget]
            private int GetSecondsLeft() => State.secondsLeft;
        }

        [RishValueType]
        public struct DayNightIndicatorState
        {
            public bool isSunAboveHorizon;
            public int secondsLeft;

            [IgnoreComparison]
            public float daytimeSeconds;
            [IgnoreComparison]
            public float nighttimeSeconds;
            [IgnoreComparison]
            public float daySeconds;

            [Default]
            private static DayNightIndicatorState Default
            {
                get
                {
                    var daytimeSeconds = ParametersDesc.Values.Daytime;
                    var nighttimeSeconds = ParametersDesc.Values.Nighttime;
                    
                    return new()
                    {
                        daytimeSeconds = daytimeSeconds,
                        nighttimeSeconds = nighttimeSeconds,
                        daySeconds = daytimeSeconds + nighttimeSeconds
                    };
                }
            }
        }
    }
}