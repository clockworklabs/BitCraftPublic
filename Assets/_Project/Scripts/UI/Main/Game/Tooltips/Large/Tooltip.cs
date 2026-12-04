using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class LargeTooltip
    {
        public partial class Tooltip : RishElement<LargeTooltipProps, TooltipState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                TooltipsInteractability.OnInteractability.Add(Sappy.SetInteracting);
            }
            void IMountingListener.ElementWillUnmount()
            {
                TooltipsInteractability.OnInteractability.Remove(Sappy.SetInteracting);
            }

            protected override Element Render()
            {
                var tip = Props.showTip
                    ? Image.Create(
                        spriteAddress: Props.anchor switch
                        {
                            TooltipAnchor.Top => "UI/tooltip-large-tip-down",
                            TooltipAnchor.RightTop or TooltipAnchor.RightMiddle or TooltipAnchor.RightBottom => "UI/tooltip-large-tip-left",
                            TooltipAnchor.Bottom => "UI/tooltip-large-tip-up",
                            TooltipAnchor.LeftTop or TooltipAnchor.LeftMiddle or TooltipAnchor.LeftBottom => "UI/tooltip-large-tip-right",
                        },
                        className: new ClassName
                        {
                            "tooltip-tip",
                            "position-absolute",
                            ComplexContainer.GetBackgroundColorClassName(false),
                            Props.anchor switch
                            {
                                TooltipAnchor.Top => new ClassName { "left-50", "top-100", "translate-x" },
                                TooltipAnchor.RightTop => new ClassName { "mt-5", "right-100" },
                                TooltipAnchor.RightMiddle => new ClassName { "top-50", "right-100", "translate-y" },
                                TooltipAnchor.RightBottom => new ClassName { "bottom-0", "mb-5", "right-100" },
                                TooltipAnchor.Bottom => new ClassName { "left-50", "bottom-100", "translate-x" },
                                TooltipAnchor.LeftBottom => new ClassName { "bottom-0", "mb-5", "left-100" },
                                TooltipAnchor.LeftMiddle => new ClassName { "top-50", "left-100", "translate-y" },
                                TooltipAnchor.LeftTop => new ClassName { "mt-5", "left-100" },
                            }
                        },
                        children: Image.Create(
                            spriteAddress: Props.anchor switch
                            {
                                TooltipAnchor.Top => "UI/tooltip-large-tip-stroke-down",
                                TooltipAnchor.RightTop or TooltipAnchor.RightMiddle or TooltipAnchor.RightBottom =>
                                    "UI/tooltip-large-tip-stroke-left",
                                TooltipAnchor.Bottom => "UI/tooltip-large-tip-stroke-up",
                                TooltipAnchor.LeftTop or TooltipAnchor.LeftMiddle or TooltipAnchor.LeftBottom =>
                                    "UI/tooltip-large-tip-stroke-right",
                            },
                            className: new ClassName
                            {
                                "position-absolute",
                                ComplexContainer.GetBorderColorClassName(false),
                                Props.anchor switch
                                {
                                    TooltipAnchor.Top => new ClassName { "left-50", "top-0", "translate-x", "mt-n1" },
                                    TooltipAnchor.RightTop or TooltipAnchor.RightMiddle or TooltipAnchor.RightBottom => new ClassName { "top-50", "right-0", "translate-y", "mr-n1" },
                                    TooltipAnchor.Bottom => new ClassName { "left-50", "bottom-0", "translate-x", "mb-n1" },
                                    TooltipAnchor.LeftTop or TooltipAnchor.LeftMiddle or TooltipAnchor.LeftBottom => new ClassName { "top-50", "left-0", "translate-y", "ml-n1" },
                                }
                            }))
                    : Element.Null;

                return Div.Create(
                    className: new ClassName
                    {
                        "large-tooltip",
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
                    children: new Children
                    {
                        Content.Create(
                            anchor: Props.anchor,
                            tooltip: new ComplexContainerProps
                            {
                                context = UIContext.HUD,
                                content = Div.Create(
                                    className: "m-5",
                                    children: Props.tooltip.content),
                                borderDetails = Props.tooltip.borderDetails
                            },
                            secondaryTooltip: new ComplexContainerProps
                            {
                                context = UIContext.HUD,
                                content = Props.secondaryTooltip.content.IsValid
                                    ? Div.Create(
                                        className: "m-5",
                                        children: Props.secondaryTooltip.content)
                                    : Element.Null,
                                borderDetails = Props.secondaryTooltip.borderDetails
                            },
                            showInteractabilityHint: Props.interactable && !State.interacting),
                        tip
                    });
            }

            [SapTarget]
            private void SetInteracting(bool value) => RishSetInteracting(value);
        }

        [RishValueType]
        public struct TooltipState
        {
            public bool interacting;

            [Default]
            private static TooltipState Default => new() { interacting = TooltipsInteractability.Interacting };
        }
    }
}