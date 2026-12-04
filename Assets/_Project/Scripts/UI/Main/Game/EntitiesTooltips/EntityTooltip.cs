using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class EntityTooltip : RishElement<EntityTooltipProps>
    {
        protected override Element Render() => LargeTooltip.Create(
            anchor: Props.anchor ?? TooltipAnchor.RightTop,
            content: Props.content,
            showTip: Props.showTip ?? true,
            interactable: Props.interactable,
            tooltip: new LargeTooltip.Details
            {
                borderDetails = RTLDetails.Complex(),
                content = Props.tooltip.IsValid ? Div.Create(className: "entity-tooltip", children: Props.tooltip) : Element.Null
            },
            secondaryTooltip: new LargeTooltip.Details
            {
                borderDetails = RTLDetails.Complex(),
                content = Props.comparisonTooltip.IsValid ? Div.Create(className: "entity-tooltip", children: Props.comparisonTooltip) : Element.Null,
                title = "Currently Equipped"
            });
    }

    [RishValueType]
    public struct EntityTooltipProps
    {
        public bool interactable;
        public Element content;
        public Element tooltip;
        public bool? showTip;
        public Element comparisonTooltip;

        public TooltipAnchor? anchor;
    }
}