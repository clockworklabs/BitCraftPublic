using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public static class SkillTypeExtensions
    {
        public static CharacterStatType GetPowerStat(this SkillType type) => type switch
        {
            SkillType.Forestry => CharacterStatType.ForestryPower,
            SkillType.Carpentry => CharacterStatType.CarpentryPower,
            SkillType.Masonry => CharacterStatType.MasonryPower,
            SkillType.Mining => CharacterStatType.MiningPower,
            SkillType.Smithing => CharacterStatType.SmithingPower,
            SkillType.Scholar => CharacterStatType.ScholarPower,
            SkillType.Leatherworking => CharacterStatType.LeatherworkingPower,
            SkillType.Hunting => CharacterStatType.HuntingPower,
            SkillType.Tailoring => CharacterStatType.TailoringPower,
            SkillType.Farming => CharacterStatType.FarmingPower,
            SkillType.Fishing => CharacterStatType.FishingPower,
            SkillType.Cooking => CharacterStatType.CookingPower,
            SkillType.Foraging => CharacterStatType.ForagingPower
        };
        public static CharacterStatType GetSpeedStat(this SkillType type) => type switch
        {
            SkillType.Forestry => CharacterStatType.ForestrySpeed,
            SkillType.Carpentry => CharacterStatType.CarpentrySpeed,
            SkillType.Masonry => CharacterStatType.MasonrySpeed,
            SkillType.Mining => CharacterStatType.MiningSpeed,
            SkillType.Smithing => CharacterStatType.SmithingSpeed,
            SkillType.Scholar => CharacterStatType.ScholarSpeed,
            SkillType.Leatherworking => CharacterStatType.LeatherworkingSpeed,
            SkillType.Hunting => CharacterStatType.HuntingSpeed,
            SkillType.Tailoring => CharacterStatType.TailoringSpeed,
            SkillType.Farming => CharacterStatType.FarmingSpeed,
            SkillType.Fishing => CharacterStatType.FishingSpeed,
            SkillType.Cooking => CharacterStatType.CookingSpeed,
            SkillType.Foraging => CharacterStatType.ForagingSpeed
        };

        public static CharacterStatType GetCritChanceStat(this SkillType type) => type switch
        {
            SkillType.Forestry => CharacterStatType.ForestryCritChance,
            SkillType.Carpentry => CharacterStatType.CarpentryCritChance,
            SkillType.Masonry => CharacterStatType.MasonryCritChance,
            SkillType.Mining => CharacterStatType.MiningCritChance,
            SkillType.Smithing => CharacterStatType.SmithingCritChance,
            SkillType.Scholar => CharacterStatType.ScholarCritChance,
            SkillType.Leatherworking => CharacterStatType.LeatherworkingCritChance,
            SkillType.Hunting => CharacterStatType.HuntingCritChance,
            SkillType.Tailoring => CharacterStatType.TailoringCritChance,
            SkillType.Farming => CharacterStatType.FarmingCritChance,
            SkillType.Fishing => CharacterStatType.FishingCritChance,
            SkillType.Foraging => CharacterStatType.ForagingCritChance,
            _ => throw new System.Exception("Unsupport skill for crit chance")
        };

        public static CharacterStatType GetCritMultiplierStat(this SkillType type) => type switch
        {
            SkillType.Forestry => CharacterStatType.ForestryCritMultiplier,
            SkillType.Carpentry => CharacterStatType.CarpentryCritMultiplier,
            SkillType.Masonry => CharacterStatType.MasonryCritMultiplier,
            SkillType.Mining => CharacterStatType.MiningCritMultiplier,
            SkillType.Smithing => CharacterStatType.SmithingCritMultiplier,
            SkillType.Scholar => CharacterStatType.ScholarCritMultiplier,
            SkillType.Leatherworking => CharacterStatType.LeatherworkingCritMultiplier,
            SkillType.Hunting => CharacterStatType.HuntingCritMultiplier,
            SkillType.Tailoring => CharacterStatType.TailoringCritMultiplier,
            SkillType.Farming => CharacterStatType.FarmingCritMultiplier,
            SkillType.Fishing => CharacterStatType.FishingCritMultiplier,
            SkillType.Foraging => CharacterStatType.ForagingCritMultiplier,
            _ => throw new System.Exception("Unsupport skill for crit multiplier")
        };
    }
}