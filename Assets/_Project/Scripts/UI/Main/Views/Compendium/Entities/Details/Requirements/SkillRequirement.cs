using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class SkillRequirement : RishElement<SkillRequirementProps>
        {
            protected override Element Render()
            {
                var skillDesc = SkillDesc.Get(Props.id);

                return HStack.Create(
                    className: "align-items-center",
                    gap: 2,
                    children: new Children
                    {
                        BadgeLabel.Create(
                            badge: skillDesc.IconAssetName,
                            label: "Profession"),
                        FlexibleRTL.Create(className: "flex-grow-1"),
                        P.Create(text: $"Lv. {Props.level} {skillDesc.Name}")
                    });
            }
        }

        [RishValueType]
        public struct SkillRequirementProps
        {
            public int id;
            public int level;
        }
    }
}