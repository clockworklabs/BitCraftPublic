using RishUI;
using RishUI.Events;
using Roots;
using UnityEngine;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class ConstructionProgressBar : RishElement<ConstructionProgressBarProps, ConstructionProgressBarState>
    {
        public ConstructionProgressBar()
        {
            RegisterCallback<HoverStartEvent>(OnHoverStart);
            RegisterCallback<HoverEndEvent>(OnHoverEnd);
        }

        protected override Element Render()
        {
            var showTooltips = Props.showTooltips || State.hovered;

            var progressBar = EffortProgressBar.Create(
                color: ProgressBar.Color.Blue,
                value: Props.progress,
                total: Props.actionsRequired);

            var buildablePercent = Props.actionsLimit / (float)Props.actionsRequired * 100;

            var materialsTooltip = Element.Null;
            var buildTooltip = Element.Null;
            if (showTooltips)
            {
                string materialsLabel;
                if (Props.actionsLimit > 0)
                {
                    var builtPercent = Props.progress / (float)Props.actionsRequired * 100;

                    buildTooltip = MotionDiv.Create(
                        className: new ClassName
                        {
                            "position-absolute",
                            "h-100"
                        },
                        initial: new Initial
                        {
                            left = false
                        },
                        animate: new Target
                        {
                            left = Length.Percent(builtPercent)
                        },
                        children: Div.Create(
                            className: new ClassName
                            {
                                "position-absolute",
                                "tooltip-bottom",
                                "tooltip-b"
                            },
                            children: SimpleTooltip.Create(
                                text: $"{{0}}% Built|~{builtPercent}",
                                anchor: TooltipAnchor.Bottom,
                                showTip: true)));

                    materialsLabel = $"{{0}}% Materials Added|~{Mathf.FloorToInt(buildablePercent)}";
                }
                else
                {
                    materialsLabel = "No Materials Added";
                }

                materialsTooltip = Div.Create(
                    className: new ClassName
                    {
                        "position-absolute",
                        "tooltip-top",
                        "tooltip-b"
                    },
                    children: SimpleTooltip.Create(
                        text: materialsLabel,
                        anchor: TooltipAnchor.Top,
                        showTip: true));
            }

            var marker = Props.actionsLimit < Props.actionsRequired
                ? MotionDiv.Create(
                    className: new ClassName
                    {
                        "construction-actions-limit",
                        "position-absolute",
                        "h-100",
                        "translate-middle-x"
                    },
                    initial: new Initial
                    {
                        left = false
                    },
                    animate: new Target
                    {
                        left = Length.Percent(buildablePercent)
                    },
                    children: materialsTooltip) // TODO: Fix z-index
                : Element.Null;

            return Div.Create(
                className: "pointer-detection",
                children: new Children
                {
                    progressBar,
                    marker,
                    // buildTooltip // TODO: Fix z-index
                });
        }

        private void OnHoverStart(HoverStartEvent evt) => SetHovered(true);
        private void OnHoverEnd(HoverEndEvent evt) => SetHovered(false);
    }

    [RishValueType]
    public struct ConstructionProgressBarProps
    {
        public int progress;
        public int actionsRequired;
        public int actionsLimit;
        public bool showTooltips;
    }

    [RishValueType]
    public struct ConstructionProgressBarState
    {
        public bool hovered;
    }
}