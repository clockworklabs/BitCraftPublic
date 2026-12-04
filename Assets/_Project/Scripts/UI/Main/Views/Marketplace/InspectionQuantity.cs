using System;
using RishUI;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class MarketplaceModal
    {
        public partial class InspectionQuantity : RishElement<InspectionQuantityProps>
        {
            protected override Element Render() => VStack.Create(
                className: new ClassName {
                    "flex-grow-1",
                    "text-center",
                    "themed",
                    "text-sand"
                },
                gap: 3,
                children: new Children
                {
                    Props.title.IsEmpty
                        ? Element.Null
                        : H5.Create(text: Props.title),
                    NumericInput.Create(
                        value: Props.value,
                        range: Props.range,
                        step: 1,
                        showMax: Props.showMax,
                        onChange: SappyProps.OnChange,
                        updateOnEveryKeystroke: true)
                });
        }

        [RishValueType]
        public struct InspectionQuantityProps
        {
            public RishString title;
            public int value;
            public Vector2Int range;
            public bool showMax;

            [IgnoreComparison]
            public Action<int> onChange;
        }
    }
}