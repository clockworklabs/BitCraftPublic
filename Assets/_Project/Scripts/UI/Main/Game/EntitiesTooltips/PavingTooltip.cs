using RishUI;


namespace BitCraft.UI.Randy
{
    public partial class PavingTooltip : RishElement<PavingTooltipProps>
    {
        protected override Element Render() => EntityTooltip.Create(
            anchor: Props.anchor,
            content: Props.content,
            tooltip: Props.id > 0
                ? PavingInfo.Create(
                    id: Props.id,
                    showHeader: true,
                    showActions: Props.showActions,
                    primaryAction: Props.primaryAction)
                : Element.Null);
    }

    [RishValueType]
    public struct PavingTooltipProps
    {
        public int id;
        public Element content;
        public bool showActions;
        public RishString primaryAction;

        public TooltipAnchor? anchor;
    }
}