namespace BitCraft.Spacetime;

public partial class ConstructionRecipeDesc
{
    public SkillType? GetSkillType()
    {
        var skillId = ExperiencePerProgress.Count > 0 ? ExperiencePerProgress[0].SkillId : 0;
        if (skillId > (int)SkillType.Any)
        {
            return (SkillType)skillId;
        }
        return null;
    }
}