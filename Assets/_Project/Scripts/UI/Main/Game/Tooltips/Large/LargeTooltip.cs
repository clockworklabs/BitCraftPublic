using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class LargeTooltip : RishElement<LargeTooltipProps>
    {
        protected override Element Render() => GameTooltip.Create(
            content: Props.content,
            tooltip: Props.tooltip.isValid ? Tooltip.Create(Props) : Element.Null,
            flippedTooltip: Props.tooltip.isValid ? Tooltip.Create(Props.Flip()) : Element.Null,
            anchor: Props.anchor);

        [RishValueType]
        public struct Details
        {
            public RishString title;
            public Element content;
            public RTLDetails borderDetails;

            public static implicit operator Details(Element content) => new()
            {
                content = content,
                borderDetails = RTLDetails.VerySimple()
            };

            public bool isValid => content.IsValid;
        }
    }

    [RishValueType]
    public struct LargeTooltipProps
    {
        public Element content;
        public LargeTooltip.Details tooltip;
        public LargeTooltip.Details secondaryTooltip;
        public bool showTip;
        public bool interactable;
        public TooltipAnchor anchor;

        public LargeTooltipProps Flip() => new()
        {
            content = content,
            tooltip = tooltip,
            secondaryTooltip = secondaryTooltip,
            showTip = showTip,
            anchor = anchor.Flip()
        };
    }
}