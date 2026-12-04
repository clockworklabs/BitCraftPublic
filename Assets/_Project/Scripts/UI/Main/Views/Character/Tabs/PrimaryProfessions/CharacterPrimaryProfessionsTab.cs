using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class CharacterPrimaryProfessionsTab : RishElement<CharacterPrimaryProfessionsProps>
    {
        protected override Element Render()
        {
            var children = new Children();
            foreach (var skillId in SkillDesc.ProfessionalSkillIds)
            {
                children.Add(PrimaryProfession.Create(key: (ulong)skillId, entityId: Props.entityId, id: skillId));
            }

            return Grid.Create(
                gap: 2,
                alignment: Grid.Alignment.Left,
                children: children);
        }
    }

    [RishValueType]
    public struct CharacterPrimaryProfessionsProps
    {
        public ulong entityId;
    }
}