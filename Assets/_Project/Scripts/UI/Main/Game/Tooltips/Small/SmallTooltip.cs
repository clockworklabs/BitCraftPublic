using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class SmallTooltip : RishElement<SmallTooltipProps>
    {
        protected override Element Render() => GameTooltip.Create(
            content: Props.content,
            tooltip: Props.tooltipContent.IsValid ? Tooltip.Create(Props) : Element.Null,
            flippedTooltip: Props.tooltipContent.IsValid ? Tooltip.Create(Props.Flip()) : Element.Null,
            anchor: Props.anchor);
    }

    [RishValueType]
    public struct SmallTooltipProps
    {
        public Element content;
        public Element tooltipContent;
        public bool showTip;
        public TooltipAnchor anchor;

        public SmallTooltipProps Flip() => new()
        {
            content = content,
            tooltipContent = tooltipContent,
            showTip = showTip,
            anchor = anchor.Flip()
        };
    }
}