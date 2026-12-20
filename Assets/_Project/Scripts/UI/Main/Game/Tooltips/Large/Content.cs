using Motion;
using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class LargeTooltip
    {
        public partial class Content : RishElement<ContentProps, ContentState>, IMountingListener
        {
            private CountdownId HintCountdown { get; set; }

            void IMountingListener.ElementDidMount()
            {
                HintCountdown.Stop();
                HintCountdown = DoMotion.Countdown(1.25f, Sappy.ShowHint);
            }
            void IMountingListener.ElementWillUnmount()
            {
                HintCountdown.Stop();
            }

            protected override Element Render()
            {
                var secondaryOnLeft = Props.anchor is TooltipAnchor.LeftBottom or TooltipAnchor.LeftMiddle or TooltipAnchor.LeftTop;

                var hasSecondary = Props.secondaryTooltip.content.IsValid;
                var tooltip = Div.Create(
                    className: new ClassName
                    {
                        "large-tooltip-content",
                        "themed",
                        "text-azure"
                    },
                    children: new Children
                    {
                        ComplexContainer.Create(props: Props.tooltip),
                        Props.showInteractabilityHint
                            ? FadeDiv.Create(
                                className: new ClassName {
                                    "position-absolute",
                                    "overflow-hidden",
                                    "ml-4",
                                    Props.anchor is TooltipAnchor.Bottom
                                        ? "top-100"
                                        : "bottom-100"
                                },
                                visible: State.showingHint,
                                preset: FadeDiv.Preset.Fast,
                                children: Square.Create(
                                    className: new ClassName
                                    {
                                        "p-2",
                                        Props.anchor is TooltipAnchor.Bottom
                                            ? "mt-n1"
                                            : "mb-n1",
                                        ComplexContainer.GetBackgroundColorClassName(Props.tooltip)
                                    },
                                    children: P.Create(text: $"Hold <style=icon>{{0}}</style> to interact|~{BasicIcons.Shift}", enableRichText: true)))
                            : Element.Null,
                        hasSecondary
                            ? SecondaryContent.Create(
                                anchor: Props.anchor,
                                tooltip: Props.secondaryTooltip)
                            : Element.Null
                    });

                return ForceInScreen.Create(
                    axis: Props.anchor is TooltipAnchor.Top or TooltipAnchor.Bottom
                        ? ForceInScreen.Axis.Horizontal
                        : ForceInScreen.Axis.Vertical,
                    content: hasSecondary && Props.anchor is not (TooltipAnchor.Top or TooltipAnchor.Bottom)
                        ? Div.Create(
                            className: new ClassName
                            {
                                "large-tooltip-double",
                                secondaryOnLeft ? "flex-row-reverse" : "flex-row"
                            },
                            children: tooltip)
                        : tooltip);
            }

            [SapTarget]
            private void ShowHint() => SetShowingHint(true);
        }

        [RishValueType]
        public struct ContentProps
        {
            public TooltipAnchor anchor;
            public ComplexContainerProps tooltip;
            public ComplexContainerProps secondaryTooltip;
            public bool showInteractabilityHint;
        }

        [RishValueType]
        public struct ContentState
        {
            public bool showingHint;
        }
    }
}