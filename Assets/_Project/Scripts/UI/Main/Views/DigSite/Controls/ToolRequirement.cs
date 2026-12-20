using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class DigSiteModal
    {
        public partial class ToolRequirement : RishElement<DigSiteToolRequirementProps>
        {
            protected override Element Render()
            {
                return VStack.Create(
                    gap: 2,
                    children: new Children
                    {
                        H5.Create(
                            className: new ClassName
                            {
                                "themed",
                                "azure"
                            },
                            text: "Required tool"),
                        HStack.Create(
                            gap: 2,
                            children: new Children
                            {
                                BadgeLabel.Create(
                                    badge: BasicIcons.Tool,
                                    label: $"Tier {{0}} {{1}}|~{Props.tier}|~{ToolTypeDesc.Get(Props.type).Name}"),
                                Props.meetsRequirement ? SmallBadge.Sufficient : SmallBadge.Insufficient
                            })
                    });
            }
        }

        [RishValueType]
        public struct DigSiteToolRequirementProps
        {
            public int tier;
            public int type;
            public bool meetsRequirement;
        }
    }
}