using RishUI;


namespace BitCraft.UI.Randy
{
    public partial class CraftingModal
    {
        public partial class Details
        {
            public partial class Inspector
            {
                private partial class Requirement : RishElement<RequirementProps>
                {
                    protected override Element Render() => HStack.Create(className: "align-items-center", gap: 2, children: new Children
                    {
                        BadgeLabel.Create(badge: Props.icon, label: Props.label),
                        FlexibleRTL.Create(className: "flex-grow-1"),
                        Props.value
                    });
                }

                [RishValueType]
                public struct RequirementProps
                {
                    public RishString icon;
                    public RishString label;
                    public Element value;
                }
            }
        }
    }
}