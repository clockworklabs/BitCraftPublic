using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class SmallTooltip
    {
        public partial class Tooltip : RishElement<SmallTooltipProps>
        {
            protected override Element Render()
            {
                var colorClassName = new ClassName { "themed", "tint-white--90", "dm-tint-wine--80", };

                return Div.Create(
                    className: new ClassName {
                        "small-tooltip",
                        Props.anchor switch
                        {
                            TooltipAnchor.Top => new ClassName
                            {
                                Props.showTip ? "mb-3" : "mb-1"
                            },
                            TooltipAnchor.RightTop or TooltipAnchor.RightMiddle or TooltipAnchor.RightBottom => new ClassName
                            {
                                Props.showTip ? "ml-3" : "ml-1"
                            },
                            TooltipAnchor.Bottom => new ClassName
                            {
                                Props.showTip ? "mt-3" : "mt-1"
                            },
                            TooltipAnchor.LeftTop or TooltipAnchor.LeftMiddle or TooltipAnchor.LeftBottom => new ClassName
                            {
                                Props.showTip ? "mr-3" : "mr-1"
                            },
                        }
                    },
                    children: Div.Create(
                        children: new Children
                        {
                            Props.showTip
                                ? Image.Create(
                                    spriteAddress: Props.anchor switch
                                    {
                                        TooltipAnchor.Top => "UI/tooltip-small-tip-down",
                                        TooltipAnchor.RightTop or TooltipAnchor.RightMiddle or TooltipAnchor.RightBottom => "UI/tooltip-small-tip-left",
                                        TooltipAnchor.Bottom => "UI/tooltip-small-tip-up",
                                        TooltipAnchor.LeftBottom or TooltipAnchor.LeftMiddle or TooltipAnchor.LeftTop => "UI/tooltip-small-tip-right",
                                    },
                                    className: new ClassName
                                    {
                                        "position-absolute",
                                        "tooltip-tip",
                                        Props.anchor switch
                                        {
                                            TooltipAnchor.Top => new ClassName { "left-50", "top-100", "translate-x" },
                                            TooltipAnchor.RightTop => new ClassName { "mt-3", "right-100" },
                                            TooltipAnchor.RightMiddle => new ClassName { "top-50", "right-100", "translate-y" },
                                            TooltipAnchor.RightBottom => new ClassName { "bottom-0", "mb-3", "right-100" },
                                            TooltipAnchor.Bottom => new ClassName { "left-50", "bottom-100", "translate-x" },
                                            TooltipAnchor.LeftBottom => new ClassName { "bottom-0", "mb-3", "left-100" },
                                            TooltipAnchor.LeftMiddle => new ClassName { "top-50", "left-100", "translate-y" },
                                            TooltipAnchor.LeftTop => new ClassName { "mt-3", "left-100" },
                                        },
                                        colorClassName
                                    })
                                : Element.Null,
                            ForceInScreen.Create(
                                axis: Props.anchor is TooltipAnchor.Top or TooltipAnchor.Bottom
                                    ? ForceInScreen.Axis.Horizontal
                                    : ForceInScreen.Axis.Vertical,
                                content: Square.Create(
                                    radius: 2,
                                    className: new ClassName
                                    {
                                        "p-3",
                                        "text-azure",
                                        "justify-content-center",
                                        "align-items-center",
                                        "text-center",
                                        colorClassName
                                    },
                                    children: Props.tooltipContent))
                        }
                    ));
            }
        }
    }
}