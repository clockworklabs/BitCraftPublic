using RishUI;
using Roots;
using UnityEngine;
using UnityEngine.UIElements;
using Image = Roots.Image;

namespace BitCraft.UI.Randy
{
    public partial class DigSiteModal
    {
        public partial class HeightProgressBar : RishElement<DigSiteHeightProgressBarProps>
        {
            protected override Element Render()
            {
                var notchHeight = (100 / (Props.amountOfNotches - 1));
                var progress = Mathf.Clamp01(Props.value);

                return Div.Create(
                    className: new ClassName { "dig-site-progress-bar" },
                    children: new Children
                    {
                        Image.Create(
                            className: new ClassName
                            {
                                "absolute-fill",
                                "tint-wine--5"
                            },
                            spriteAddress: "UI/progressbar-vertical-fill"),
                        Props.digDirection != DigDirection.None
                            ? MotionDiv.Create(
                                key: 1,
                                className: new ClassName
                                {
                                    "absolute-fill",
                                    "bg-sea--3",
                                },
                                initial: new Initial
                                {
                                    bottom = Length.Percent(50),
                                    top = Length.Percent(50)
                                },
                                animate: new Target
                                {
                                    bottom = Props.digDirection == DigDirection.Down ? Length.Percent(50 - notchHeight * Props.currentElevationFinalElevationDelta) : Length.Percent(50),
                                    top = Props.digDirection == DigDirection.Up ? Length.Percent(50 - notchHeight * Props.currentElevationFinalElevationDelta) : Length.Percent(50),
                                })
                            : Element.Null,
                        Props.digDirection != DigDirection.None
                            ? MotionDiv.Create(
                                key: 2,
                                className: new ClassName
                                {
                                    "absolute-fill",
                                    "bg-sea",
                                },
                                initial: new Initial
                                {
                                    bottom = false,
                                    top = false
                                },
                                animate: new Target
                                {
                                    bottom = Props.digDirection == DigDirection.Down ? Length.Percent(50 - notchHeight * progress) : Length.Percent(50),
                                    top = Props.digDirection == DigDirection.Up ? Length.Percent(50 - notchHeight * progress) : Length.Percent(50),
                                })
                            : Element.Null,
                        Image.Create(
                            className: new ClassName
                            {
                                "absolute-fill",
                                "themed",
                                "tint-wine--2",
                            },
                            spriteAddress: "UI/progressbar-vertical-border")
                    });
            }
        }

        [RishValueType]
        public struct DigSiteHeightProgressBarProps
        {
            public DigDirection digDirection;
            public float value;
            public int amountOfNotches;
            public int currentElevationFinalElevationDelta;
        }
    }
}