using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class CharacterSecondaryProfessionsTab : RishElement<CharacterSecondaryProfessionsProps>
    {
        protected override Element Render()
        {
            var children = new Children();
            foreach (var skillId in SkillDesc.NonProfessionalSkillIds)
            {
                children.Add(SecondaryProfession.Create(entityId: Props.entityId, id: skillId));
            }

            return VScrollView.Create(
                className: "flex-grow-1",
                gap: 2,
                children: children);
        }
    }

    [RishValueType]
    public struct CharacterSecondaryProfessionsProps
    {
        public ulong entityId;
    }
}