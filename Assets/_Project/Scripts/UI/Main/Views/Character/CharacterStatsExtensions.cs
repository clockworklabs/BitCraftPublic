using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public enum StatFormat
    {
        Unformatted,
        TotalPercentage,
        RelativePercentage,
        TotalInteger,
        RelativeInteger,
        TotalDecimal,
        RelativeDecimal,
        PerSecond
    }

    public static class CharacterStatsExtensions
    {
        public static string GetTitle(this CharacterStatType statType) => CharacterStatDesc.Get(statType)?.Name ?? statType.ToString();

        public static string GetShortTitle(this CharacterStatType statType) => statType switch
        {
            CharacterStatType.ForestrySpeed or
            CharacterStatType.CarpentrySpeed or
            CharacterStatType.MasonrySpeed or
            CharacterStatType.MiningSpeed or
            CharacterStatType.SmithingSpeed or
            CharacterStatType.ScholarSpeed or
            CharacterStatType.LeatherworkingSpeed or
            CharacterStatType.HuntingSpeed or
            CharacterStatType.TailoringSpeed or
            CharacterStatType.FarmingSpeed or
            CharacterStatType.FishingSpeed or
            CharacterStatType.CookingSpeed or
            CharacterStatType.ForagingSpeed => "Speed",
            CharacterStatType.ForestryPower or
            CharacterStatType.CarpentryPower or
            CharacterStatType.MasonryPower or
            CharacterStatType.MiningPower or
            CharacterStatType.SmithingPower or
            CharacterStatType.ScholarPower or
            CharacterStatType.LeatherworkingPower or
            CharacterStatType.HuntingPower or
            CharacterStatType.TailoringPower or
            CharacterStatType.FarmingPower or
            CharacterStatType.FishingPower or
            CharacterStatType.CookingPower or
            CharacterStatType.ForagingPower => "Total Power",
            CharacterStatType.ForestryCritMultiplier or
            CharacterStatType.CarpentryCritMultiplier or
            CharacterStatType.MasonryCritMultiplier or
            CharacterStatType.MiningCritMultiplier or
            CharacterStatType.SmithingCritMultiplier or
            CharacterStatType.ScholarCritMultiplier or
            CharacterStatType.LeatherworkingCritMultiplier or
            CharacterStatType.HuntingCritMultiplier or
            CharacterStatType.TailoringCritMultiplier or
            CharacterStatType.FarmingCritMultiplier or
            CharacterStatType.FishingCritMultiplier or
            CharacterStatType.ForagingCritMultiplier => "Crit Multiplier",
            CharacterStatType.ForestryCritChance or
            CharacterStatType.CarpentryCritChance or
            CharacterStatType.MasonryCritChance or
            CharacterStatType.MiningCritChance or
            CharacterStatType.SmithingCritChance or
            CharacterStatType.ScholarCritChance or
            CharacterStatType.LeatherworkingCritChance or
            CharacterStatType.HuntingCritChance or
            CharacterStatType.TailoringCritChance or
            CharacterStatType.FarmingCritChance or
            CharacterStatType.FishingCritChance or
            CharacterStatType.ForagingCritChance => "Crit Chance",
            _ => GetTitle(statType)
        };

        // Ticket : https://www.notion.so/clockworklabs/Character-A3-Latest-ddaee92c5e834436bdc1999e571955d9#18b25b55ce8e46f9b1afd7078d31d5aa
        public static string GetIconAddress(this CharacterStatType statType) => statType switch
        {
            // Base Stat Group
            CharacterStatType.MaxHealth => BasicIcons.Health,
            CharacterStatType.MaxStamina => BasicIcons.Stamina,
            CharacterStatType.MaxSatiation => BasicIcons.MediumStomach,
            CharacterStatType.SatiationRegenRate => BasicIcons.Decrease,
            CharacterStatType.MovementMultiplier => BasicIcons.Move,
            CharacterStatType.CartSpeed => BasicIcons.Move,
            CharacterStatType.MountSpeed => BasicIcons.Move,
            CharacterStatType.BoatSpeed => BasicIcons.Move,
            CharacterStatType.SprintMultiplier => BasicIcons.Sprint,
            CharacterStatType.SprintStaminaDrain => BasicIcons.Decrease,

            // Regen Stat Group
            CharacterStatType.ActiveHealthRegenRate => BasicIcons.Health,
            CharacterStatType.PassiveHealthRegenRate => BasicIcons.Health,
            CharacterStatType.ActiveStaminaRegenRate => BasicIcons.Stamina,
            CharacterStatType.PassiveStaminaRegenRate => BasicIcons.Stamina,

            // Regen Stat Group Group - Not Yet Implemented
            // CharacterStatType.TotalHealthDrain => BasicIcons.Health,
            // CharacterStatType.TotalStaminaDrain => BasicIcons.Stamina,
            // CharacterStatType.HungerDrainRate => BasicIcons.Decrease,

            // Combat Stat Group
            CharacterStatType.Armor => BasicIcons.Armor,
            CharacterStatType.Evasion => BasicIcons.Dodge,
            CharacterStatType.Strength => BasicIcons.Weapon,
            CharacterStatType.Accuracy => BasicIcons.Reticle,
            CharacterStatType.HuntingWeaponPower => BasicIcons.Weapon,
            CharacterStatType.CooldownMultiplier => BasicIcons.Timer,

            // All Professions Stat Group
            CharacterStatType.GatheringSpeed => BasicIcons.Store,
            CharacterStatType.CraftingSpeed => BasicIcons.Tool,
            CharacterStatType.BuildingSpeed => BasicIcons.Durability,

            // Environment Stat Group
            CharacterStatType.HeatProtection => BasicIcons.Fire,
            CharacterStatType.ColdProtection => BasicIcons.Ice,

            // Else : If not specified in the document
            // Anything with "Speed" uses the "Sprint" icon. Anything with Power uses the "Damage" icon.
            // (ie. MiningSpeed and MiningPower)
            // Ideally we want to have unique icons per stat but it's not the goal for A3.
            // Please define the stat -> icon map when icons are ready.
            CharacterStatType.ForestrySpeed or
            CharacterStatType.CarpentrySpeed or
            CharacterStatType.MasonrySpeed or
            CharacterStatType.MiningSpeed or
            CharacterStatType.SmithingSpeed or
            CharacterStatType.ScholarSpeed or
            CharacterStatType.LeatherworkingSpeed or
            CharacterStatType.HuntingSpeed or
            CharacterStatType.TailoringSpeed or
            CharacterStatType.FarmingSpeed or
            CharacterStatType.FishingSpeed or
            CharacterStatType.CookingSpeed or
            CharacterStatType.ForagingSpeed => BasicIcons.Sprint,

            // Else : Power => Damage Icon
            CharacterStatType.ForestryPower or
            CharacterStatType.CarpentryPower or
            CharacterStatType.MasonryPower or
            CharacterStatType.MiningPower or
            CharacterStatType.SmithingPower or
            CharacterStatType.ScholarPower or
            CharacterStatType.LeatherworkingPower or
            CharacterStatType.HuntingPower or
            CharacterStatType.TailoringPower or
            CharacterStatType.FarmingPower or
            CharacterStatType.FishingPower or
            CharacterStatType.CookingPower or
            CharacterStatType.ForagingPower => BasicIcons.Damage,

            // Else, undefined or default cases => use Hexgram
            CharacterStatType.ToolbeltSlots or
            CharacterStatType.DefenseLevel or
            CharacterStatType.ClimbProficiency or
            CharacterStatType.ExperienceRate or
            _ => BasicIcons.Hexagram
        };

        public static StatFormat GetFormat(this CharacterStatType statType) => statType switch
        {
            CharacterStatType.ForestrySpeed or
            CharacterStatType.CarpentrySpeed or
            CharacterStatType.MasonrySpeed or
            CharacterStatType.MiningSpeed or
            CharacterStatType.SmithingSpeed or
            CharacterStatType.ScholarSpeed or
            CharacterStatType.LeatherworkingSpeed or
            CharacterStatType.HuntingSpeed or
            CharacterStatType.TailoringSpeed or
            CharacterStatType.FarmingSpeed or
            CharacterStatType.FishingSpeed or
            CharacterStatType.CookingSpeed or
            CharacterStatType.ForagingSpeed or
            CharacterStatType.BuildingSpeed or
            CharacterStatType.CraftingSpeed or
            CharacterStatType.GatheringSpeed => StatFormat.RelativePercentage,
            CharacterStatType.MaxHealth or
            CharacterStatType.MaxStamina or
            CharacterStatType.MaxSatiation or
            CharacterStatType.Armor or
            CharacterStatType.Evasion or
            CharacterStatType.Accuracy or
            CharacterStatType.HuntingWeaponPower or
            CharacterStatType.Strength or
            CharacterStatType.ColdProtection or
            CharacterStatType.HeatProtection or
            CharacterStatType.ForestryPower or
            CharacterStatType.CarpentryPower or
            CharacterStatType.MasonryPower or
            CharacterStatType.MiningPower or
            CharacterStatType.SmithingPower or
            CharacterStatType.ScholarPower or
            CharacterStatType.LeatherworkingPower or
            CharacterStatType.HuntingPower or
            CharacterStatType.TailoringPower or
            CharacterStatType.FarmingPower or
            CharacterStatType.FishingPower or
            CharacterStatType.CookingPower or
            CharacterStatType.ForagingPower => StatFormat.TotalInteger,
            CharacterStatType.MovementMultiplier or
            CharacterStatType.CartSpeed or
            CharacterStatType.MountSpeed or
            CharacterStatType.BoatSpeed or
            CharacterStatType.SprintMultiplier or
            CharacterStatType.CooldownMultiplier or
            CharacterStatType.CarpentryCritChance or
            CharacterStatType.FarmingCritChance or
            CharacterStatType.FishingCritChance or
            CharacterStatType.ForagingCritChance or
            CharacterStatType.ForestryCritChance or
            CharacterStatType.HexiteGatheringCritChance or
            CharacterStatType.HuntingCritChance or
            CharacterStatType.LeatherworkingCritChance or
            CharacterStatType.MasonryCritChance or
            CharacterStatType.MiningCritChance or
            CharacterStatType.ScholarCritChance or
            CharacterStatType.SmithingCritChance or
            CharacterStatType.TailoringCritChance => StatFormat.TotalPercentage,
            CharacterStatType.ForestryCritMultiplier or
            CharacterStatType.CarpentryCritMultiplier or
            CharacterStatType.MasonryCritMultiplier or
            CharacterStatType.MiningCritMultiplier or
            CharacterStatType.SmithingCritMultiplier or
            CharacterStatType.ScholarCritMultiplier or
            CharacterStatType.LeatherworkingCritMultiplier or
            CharacterStatType.HuntingCritMultiplier or
            CharacterStatType.TailoringCritMultiplier or
            CharacterStatType.FarmingCritMultiplier or
            CharacterStatType.FishingCritMultiplier or
            CharacterStatType.ForagingCritMultiplier or
            CharacterStatType.HexiteGatheringCritMultiplier or
            CharacterStatType.SprintStaminaDrain => StatFormat.TotalDecimal,
            CharacterStatType.ActiveHealthRegenRate or
            CharacterStatType.ActiveStaminaRegenRate or
            CharacterStatType.PassiveHealthRegenRate or
            CharacterStatType.PassiveStaminaRegenRate => StatFormat.PerSecond,
            _ => StatFormat.Unformatted
        };

        public static string Format(this float value, StatFormat format) => format switch
        {
            StatFormat.TotalPercentage => $"{{0}}%|~{value * 100:N0}",
            StatFormat.RelativePercentage => value >= 1
                ? $"+{{0}}%|~{(value - 1) * 100:N0}"
                : $"{{0}}%|~{(value - 1) * 100:N0}",
            StatFormat.TotalInteger => $"{value:N0}",
            StatFormat.RelativeInteger => value >= 0
                ? $"+{{0}}|~{value:N0}"
                : $"{value:N0}",
            StatFormat.TotalDecimal => $"{value:N2}",
            StatFormat.RelativeDecimal => value >= 0
                ? $"+{{0}}|~{value:N2}"
                : $"{value:N2}",
            StatFormat.PerSecond => value >= 0
                ? $"+{{0}} / second|~{value:N2}"
                : $"{{0}} / second|~{value:N2}",
            StatFormat.Unformatted => $"{value}"
        };
    }
}
