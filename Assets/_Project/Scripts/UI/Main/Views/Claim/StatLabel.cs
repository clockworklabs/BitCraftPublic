using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class ClaimModalView
    {
        public partial class StatLabel : RishElement<StatLabelProps>
        {
            protected override Element Render() => SimpleContainer.Create(
                className: new ClassName
                {
                    "claim-stats",
                    "flex-basis-25",
                    "justify-content-center",
                    "align-items-center"
                },
                content: BadgeLabel.Create(
                    badge: Props.icon,
                    label: Props.label,
                    bold: true));
        }

        [RishValueType]
        public struct StatLabelProps
        {
            public RishString icon;
            public RishString label;
        }
    }
}