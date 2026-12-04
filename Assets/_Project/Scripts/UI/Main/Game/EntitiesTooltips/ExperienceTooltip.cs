using RishUI;


namespace BitCraft.UI.Randy
{
    public partial class ExperienceTooltip : RishElement<ExperienceTooltipProps>
    {
        protected override Element Render() => EntityTooltip.Create(
            anchor: Props.anchor,
            content: Props.content,
            tooltip: Props.id > 0
                ? ExperienceInfo.Create(
                    id: Props.id,
                    amount: Props.experienceAmount,
                    showHeader: true)
                : Element.Null);
    }

    [RishValueType]
    public struct ExperienceTooltipProps
    {
        public int id;
        public int experienceAmount;
        public Element content;
        public bool showActions;
        public RishString primaryAction;

        public TooltipAnchor? anchor;
    }
}