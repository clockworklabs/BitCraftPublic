using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class DigSiteModal
    {
        public partial class HeightInfo : RishElement<DigSiteHeightInfoProps>
        {
            protected override Element Render()
            {
                var amountOfNotches = Mathf.Abs(Props.finalDigElevation - Props.elevation) <= 2 ? 5 : 11;

                return Div.Create(
                    className: new ClassName { "dig-site-height-info" },
                    children: new Children
                    {
                        RTLSquare.Create(
                            className: new ClassName
                            {
                                "absolute-fill",
                                "themed",
                                "tint-wine--2"
                            },
                            details: RTLDetails.Simple()),
                        HStack.Create(
                            gap: 2,
                            className: new ClassName
                            {
                                "flex-grow-1",
                                "p-4"
                            },
                            children: new Children
                            {
                                HeightNotches.Create(
                                    elevation: Props.elevation,
                                    amountOfNotches: amountOfNotches),
                                HeightProgressBar.Create(
                                    digDirection: Props.digDirection,
                                    value: Props.progress,
                                    amountOfNotches: amountOfNotches,
                                    currentElevationFinalElevationDelta: Mathf.Abs(Props.finalDigElevation - Props.elevation)),
                                HeightIndicators.Create(
                                    elevation: Props.elevation,
                                    originalElevation: Props.originalElevation,
                                    amountOfNotches: amountOfNotches)
                            })
                    }
                );
            }
        }

        [RishValueType]
        public struct DigSiteHeightInfoProps
        {
            public int elevation;
            public int originalElevation;
            public DigDirection digDirection;
            public float progress;
            public int finalDigElevation;
        }
    }
}