using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class EntityAssociatedSkills : RishElement<EntityAssociatedSkillsProps>
    {
        protected override Element Render()
        {
            var children = new Children();
            foreach (var skillId in Props.skills)
            {
                if (!SkillDesc.TryGet(skillId, out var skill))
                {
                    continue;
                }

                children.Add(Square.Create(
                    className: new ClassName
                    {
                        "themed",
                        "tint-wine--1",
                        "align-items-center",
                        "justify-content-center"
                    },
                    children: Icon.Create(size: 5, symbol: skill.IconAssetName)));
            }

            return VStack.Create(
                gap: 2,
                children: new Children
                {
                    H6.Create(text: "Associated Skills"),
                    HStack.Create(
                        className: "align-self-center",
                        gap: 1,
                        children: children)
                });
        }
    }

    [RishValueType]
    public struct EntityAssociatedSkillsProps
    {
        public RishList<int> skills;
    }
}