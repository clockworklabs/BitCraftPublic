using RishUI;


namespace BitCraft.UI.Randy
{
    public partial class PillarShapingTooltip : RishElement<PillarShapingTooltipProps>
    {
        protected override Element Render() => EntityTooltip.Create(
            anchor: Props.anchor,
            content: Props.content,
            tooltip: Props.id > 0
                ? PillarShapingInfo.Create(
                    id: Props.id,
                    showHeader: true,
                    showActions: Props.showActions,
                    primaryAction: Props.primaryAction,
                    playerBased: Props.playerBased ?? Player.Local != null)
                : Element.Null);
    }

    [RishValueType]
    public struct PillarShapingTooltipProps
    {
        public int id;
        public Element content;
        public bool showActions;
        public RishString primaryAction;

        public TooltipAnchor? anchor;
        public bool? playerBased;
    }
}