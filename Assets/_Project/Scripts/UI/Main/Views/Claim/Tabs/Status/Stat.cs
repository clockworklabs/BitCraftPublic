using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class ClaimStatusTab
    {
        public partial class Stat : RishElement<StatProps>
        {
            protected override Element Render() => HStack.Create(
                gap: 2,
                className: new ClassName
                {
                    "w-100",
                    "align-items-center",
                },
                children: new Children
                {
                    BadgeLabel.Create(badge: Props.icon, label: Props.label),
                    FlexibleRTL.Create(className: "flex-grow-1"),
                    H6.Create(className: "text-center-right", text: Props.value),
                });
        }

        [RishValueType]
        public struct StatProps
        {
            public RishString icon;
            public RishString label;
            public RishString value;
        }
    }
}