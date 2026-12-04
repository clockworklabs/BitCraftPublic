namespace BitCraft.Spacetime
{
    public partial class CraftingRecipeDesc
    {
        public string GetRecipeName(DbConnection regionConnection) => CraftedItemStacks.FirstOrDefault()?.GetName(regionConnection);
        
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
}
