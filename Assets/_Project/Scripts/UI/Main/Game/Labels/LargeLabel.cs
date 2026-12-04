using RishUI;


namespace BitCraft.UI.Randy
{
    public partial class LargeLabel : RishElement<LargeLabelProps>
    {
        protected override Element Render() => HStack.Create(
            className: new ClassName
            {
                "themed",
                "text-azure",
                "align-items-center"
            },
            gap: 1,
            children: new Children
            {
                BuffDebuffBadge.Create(color: Props.badgeColor, icon: Props.badgeIcon),
                P.Create(text: Props.label)
            });
    }

    [RishValueType]
    public struct LargeLabelProps
    {
        public BuffDebuffBadge.Color badgeColor;
        public RishString badgeIcon;
        public RishString label;
    }
}