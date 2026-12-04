using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class CharacterModal
    {
        public partial class AbstractStat : RishElement<AbstractStatProps>
        {
            protected override Element Render()
            {
                var content = HStack.Create(
                    className: "align-items-center",
                    children: new Children
                    {
                        Div.Create(
                            className: "flex-grow-1",
                            children: BadgeLabel.Create(
                                label: Props.title,
                                badge: Props.icon)
                        ),
                        P.Create(className: "text-right", text: Props.value.Format(Props.format))
                    });

                if (!Props.tooltip.IsValid)
                {
                    return content;
                }

                return LargeTooltip.Create(
                    anchor: TooltipAnchor.RightMiddle,
                    content: content,
                    tooltip: new LargeTooltip.Details
                    {
                        borderDetails = RTLDetails.Balanced(),
                        content = Props.tooltip
                    },
                    showTip: true);
            }
        }

        [RishValueType]
        public struct AbstractStatProps
        {
            public RishString icon;
            public RishString title;
            public float value;
            public StatFormat format;

            public Element tooltip;
        }
    }
}