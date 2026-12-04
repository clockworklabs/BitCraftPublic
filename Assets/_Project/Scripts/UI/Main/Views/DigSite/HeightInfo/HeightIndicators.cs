using System;
using RishUI;
using Roots;
using UnityEngine;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class DigSiteModal
    {
        public partial class HeightIndicators : RishElement<DigSiteHeightIndicatorsProps>
        {
            protected override Element Render()
            {
                var heightDifference = Props.originalElevation - Props.elevation;

                var currentHeightIndicator = Div.Create(
                    key: heightDifference == 0 ? (ulong)1 : 2, // This is because UI Toolkit fails to re-layout properly if we reuse the elements
                    className: new ClassName
                    {
                        "position-absolute",
                        "top-50",
                        "translate-y",
                        "w-100"
                    },
                    children: heightDifference == 0
                        ? HeightIndicator.Create(
                            showRTL: true,
                            content: VStack.Create(
                                gap: 2,
                                children: new Children
                                {
                                    HeightLabel.Create(
                                        title: "Current Height",
                                        height: Props.elevation),
                                    HeightLabel.Create(
                                        title: "Natural Height",
                                        height: Props.elevation,
                                        isSemiTransparent: true)
                                }))
                        : HeightIndicator.Create(
                            showRTL: true,
                            content: HeightLabel.Create(
                                title: "Current Height",
                                height: Props.elevation)));

                var amountOfNotchesUpOrDown = Props.amountOfNotches / 2;
                var topNotchElevation = Props.elevation + amountOfNotchesUpOrDown;
                var notchHeight = 100 / (float)(Props.amountOfNotches - 1);
                var naturalHeightOffsetPercentage = notchHeight * (topNotchElevation - Props.originalElevation);
                // var magicValue = naturalHeightOffset * -0.375f;
                var absHeightDifference = Mathf.Abs(heightDifference);
                var isNaturalHeightOnEdge = absHeightDifference >= amountOfNotchesUpOrDown;
                var isNaturalHeightOverflowing = isNaturalHeightOnEdge && absHeightDifference > amountOfNotchesUpOrDown;
                var isNaturalHeightCentered = !isNaturalHeightOnEdge && (Props.amountOfNotches <= 5 || heightDifference > 1);

                var naturalHeightIndicator = heightDifference != 0
                    ? Div.Create(
                        className: new ClassName
                        {
                            "position-absolute",
                            isNaturalHeightCentered ? "translate-y" : string.Empty,
                            "w-100"
                        },
                        style: isNaturalHeightOnEdge
                            ? heightDifference > 0
                                ? new Style { top = 0 }
                                : new Style { bottom = 0 }
                            : new Style { top = Length.Percent(naturalHeightOffsetPercentage) },
                        children: HeightIndicator.Create(
                            showRTL: !isNaturalHeightOverflowing,
                            alignment: isNaturalHeightCentered
                                ? HeightIndicator.Alignment.Center
                                : isNaturalHeightOnEdge
                                    ? heightDifference > 0
                                        ? HeightIndicator.Alignment.Top
                                        : HeightIndicator.Alignment.Bottom
                                    : heightDifference > 0
                                        ? HeightIndicator.Alignment.Bottom
                                        : HeightIndicator.Alignment.Top,
                            content: HeightLabel.Create(
                                title: "Natural Height",
                                height: Props.originalElevation,
                                isSemiTransparent: true)))
                    : Element.Null;

                return Div.Create(
                    className: "flex-basis-50",
                    children: new Children
                    {
                        currentHeightIndicator,
                        naturalHeightIndicator
                    }
                );
            }
        }

        [RishValueType]
        public struct DigSiteHeightIndicatorsProps
        {
            public int elevation;
            public int originalElevation;
            public int amountOfNotches;
        }
    }
}