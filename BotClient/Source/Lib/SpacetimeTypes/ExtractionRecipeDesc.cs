namespace BitCraft.Spacetime;

public partial class ExtractionRecipeDesc
{
    public SkillType? GetSkillType()
    {
        if (ExperiencePerProgress.Count <= 0)
        {
            return null;
        }

        var skillId = ExperiencePerProgress[0].SkillId;
        if (skillId > (int)SkillType.Any)
        {
            return (SkillType)skillId;
        }

        return null;
    }
}