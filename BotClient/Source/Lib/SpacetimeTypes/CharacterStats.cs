namespace BitCraft.Spacetime
{
    public partial class CharacterStatsState
    {
        public float GetStat(CharacterStatType type)
        {
            return Values[(int)type];
        }

        public float GetSkillSpeed(SkillType? skill)
        {
            if (skill.HasValue)
            {
                return GetSkillSpeed(skill.Value);
            }
            return 1f;
        }

        public float GetSkillSpeed(SkillType skill)
        {
            switch (skill)
            {
                case SkillType.Forestry: return GetStat(CharacterStatType.ForestrySpeed);
                case SkillType.Carpentry: return GetStat(CharacterStatType.CarpentrySpeed);
                case SkillType.Masonry: return GetStat(CharacterStatType.MasonrySpeed);
                case SkillType.Mining: return GetStat(CharacterStatType.MiningSpeed);
                case SkillType.Smithing: return GetStat(CharacterStatType.SmithingSpeed);
                case SkillType.Scholar: return GetStat(CharacterStatType.ScholarSpeed);
                case SkillType.Leatherworking: return GetStat(CharacterStatType.LeatherworkingSpeed);
                case SkillType.Hunting: return GetStat(CharacterStatType.HuntingSpeed);
                case SkillType.Tailoring: return GetStat(CharacterStatType.TailoringSpeed);
                case SkillType.Farming: return GetStat(CharacterStatType.FarmingSpeed);
                case SkillType.Fishing: return GetStat(CharacterStatType.FishingSpeed);
                case SkillType.Cooking: return GetStat(CharacterStatType.CookingSpeed);
                case SkillType.Foraging: return GetStat(CharacterStatType.ForagingSpeed);
                default: return 1f;
            }
        }

        public float GetSkillPower(SkillType? skill)
        {
            if (skill.HasValue)
            {
                return GetSkillPower(skill.Value);
            }
            return 0f;
        }

        public float GetSkillPower(SkillType skill)
        {
            switch (skill)
            {
                case SkillType.Forestry: return GetStat(CharacterStatType.ForestryPower);
                case SkillType.Carpentry: return GetStat(CharacterStatType.CarpentryPower);
                case SkillType.Masonry: return GetStat(CharacterStatType.MasonryPower);
                case SkillType.Mining: return GetStat(CharacterStatType.MiningPower);
                case SkillType.Smithing: return GetStat(CharacterStatType.SmithingPower);
                case SkillType.Scholar: return GetStat(CharacterStatType.ScholarPower);
                case SkillType.Leatherworking: return GetStat(CharacterStatType.LeatherworkingPower);
                case SkillType.Hunting: return GetStat(CharacterStatType.HuntingPower);
                case SkillType.Tailoring: return GetStat(CharacterStatType.TailoringPower);
                case SkillType.Farming: return GetStat(CharacterStatType.FarmingPower);
                case SkillType.Fishing: return GetStat(CharacterStatType.FishingPower);
                case SkillType.Cooking: return GetStat(CharacterStatType.CookingPower);
                case SkillType.Foraging: return GetStat(CharacterStatType.ForagingPower);
                default: return 1f;
            }
        }
    }
}
