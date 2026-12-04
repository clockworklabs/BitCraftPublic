using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class ToolRequirement : RishElement<ToolRequirementProps>
        {
            protected override Element Render()
            {
                var toolText = Props.tier > 0 ? $"{TierFormat.LongName(Props.tier)} {ToolTypeDesc.Get(Props.id).Name}" : ToolTypeDesc.Get(Props.id).Name;

                return HStack.Create(
                    className: "align-items-center",
                    gap: 2,
                    children: new Children
                    {
                        BadgeLabel.Create(
                            badge: BasicIcons.Tool,
                            label: "Tool"),
                        FlexibleRTL.Create(className: "flex-grow-1"),
                        P.Create(text: toolText)
                    });
            }
        }

        [RishValueType]
        public struct ToolRequirementProps
        {
            public int id;
            public int tier;
        }
    }
}