using System.Collections.Generic;
using System.Linq;
using UnityEngine.Android;

namespace BitCraft.Spacetime
{
    public partial class CharacterStatDesc
    {
        public static IEnumerable<CharacterStatDesc> Enumerator
        {
            get
            {
                return SpacetimeService.conn.Db.CharacterStatDesc.Iter();
            }
        }

        public static CharacterStatDesc Get(int id)
        {
            return Get((CharacterStatType)id);
        }

        public static CharacterStatDesc Get(CharacterStatType id)
        {
            return SpacetimeService.conn.Db.CharacterStatDesc.StatType.Find((int)id);
        }

        internal static int IndexOf(List<CsvStatEntry> stats, CharacterStatType type)
        {
            int statIndex = 0;
            for (; statIndex < stats.Count; statIndex++)
            {
                if (stats[statIndex].Id == type)
                {
                    break;
                }
            }
            if (statIndex >= stats.Count)
            {
                return -1;
            }
            return statIndex;
        }

        public static string StatDetailString(CsvStatEntry stat, bool displayName = true, float? valueOverride = null)
        {
            string str;

            var statSign = stat.Value > 0 ? "+" : "";

            var statName = displayName ? Get(stat.Id).Name : "";

            var value = valueOverride.HasValue ? valueOverride.Value : stat.Value;

            if (stat.IsPct)
            {
                str = $"{{0}} {{1}}{{2}}%|~{statName}|~{statSign}|~{value * 100}";
            }
            else
            {
                str = $"{{0}} {{1}}{{2}}|~{statName}|~{statSign}|~{value}";
            }
            return str;
        }

        public static string StatsDetailsString(List<CsvStatEntry> stats, string linePrefix = "")
        {
            string str = "";

            // Make sure the stats keep the same order
            var statsList = stats.ToList();
            statsList.Sort((a, b) => (a.IsPct ? 100000000 : 0 + (int)a.Id) - (b.IsPct ? 100000000 + (int)b.Id : 0));

            foreach (var stat in statsList)
            {
                str = $"{{0}}{{1}}{{2}}\n|~{str}|~{linePrefix}|~{StatDetailString(stat)}";
            }
            return str;
        }

        /*
        public static CharacterStatDesc FilterByType(CharacterStatType type)//DAB Note: remove this when STDB fixes this bug
        {
            return Query(a => a.StatType == type).FirstOrDefault();
        }
        */
    }

    public partial class CharacterStatsState
    {
        public static CharacterStatsState Get(ulong entityId) => SpacetimeService.conn.Db.CharacterStatsState.EntityId.Find(entityId);
        public static bool TryGet(ulong entityId, out CharacterStatsState result)
        {
            result = Get(entityId);
            return result != null;
        }

        public static float Stat(ulong id, CharacterStatType type)
        {
            var stats = SpacetimeService.conn.Db.CharacterStatsState.EntityId.Find(id);
            return stats != null ? stats.GetStat(type) : 0f;
        }

        public static float StatSkillSpeed(ulong id, SkillType? skill)
        {
            CharacterStatsState stats = SpacetimeService.conn.Db.CharacterStatsState.EntityId.Find(id);
            if (stats != null)
            {
                return stats.GetSkillSpeed(skill);
            }
            return 0f;
        }

        public static float StatSkillPower(ulong id, SkillType? skill)
        {
            CharacterStatsState stats = SpacetimeService.conn.Db.CharacterStatsState.EntityId.Find(id);
            if (stats != null)
            {
                return stats.GetSkillPower(skill);
            }
            return 0f;
        }

        public static float StatSkillCritChance(ulong id, SkillType? skill)
        {
            CharacterStatsState stats = SpacetimeService.conn.Db.CharacterStatsState.EntityId.Find(id);
            if (stats != null)
            {
                return stats.GetSkillCritChance(skill);
            }
            return 0f;
        }

        public static float StatSkillCritMultiplier(ulong id, SkillType? skill)
        {
            CharacterStatsState stats = SpacetimeService.conn.Db.CharacterStatsState.EntityId.Find(id);
            if (stats != null)
            {
                return stats.GetSkillCritMultiplier(skill);
            }
            return 0f;
        }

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
                case SkillType.Construction: return GetStat(CharacterStatType.ConstructionPower);
                default: return 0f;
            }
        }

        public float GetSkillCritMultiplier(SkillType? skill)
        {
            if (skill.HasValue)
            {
                return GetSkillCritMultiplier(skill.Value);
            }
            return 0f;
        }

        public float GetSkillCritMultiplier(SkillType skill)
        {
            switch (skill)
            {
                case SkillType.Forestry: return 1f + GetStat(CharacterStatType.ForestryCritMultiplier);
                case SkillType.Carpentry: return 1f + GetStat(CharacterStatType.CarpentryCritMultiplier);
                case SkillType.Masonry: return 1f + GetStat(CharacterStatType.MasonryCritMultiplier);
                case SkillType.Mining: return 1f + GetStat(CharacterStatType.MiningCritMultiplier);
                case SkillType.Smithing: return 1f + GetStat(CharacterStatType.SmithingCritMultiplier);
                case SkillType.Scholar: return 1f + GetStat(CharacterStatType.ScholarCritMultiplier);
                case SkillType.Leatherworking: return 1f + GetStat(CharacterStatType.LeatherworkingCritMultiplier);
                case SkillType.Hunting: return 1f + GetStat(CharacterStatType.HuntingCritMultiplier);
                case SkillType.Tailoring: return 1f + GetStat(CharacterStatType.TailoringCritMultiplier);
                case SkillType.Farming: return 1f + GetStat(CharacterStatType.FarmingCritMultiplier);
                case SkillType.Fishing: return 1f + GetStat(CharacterStatType.FishingCritMultiplier);
                case SkillType.Foraging: return 1f + GetStat(CharacterStatType.ForagingCritMultiplier);
                default: return 1f;
            }
        }


        public float GetSkillCritChance(SkillType? skill)
        {
            if (skill.HasValue)
            {
                return GetSkillCritChance(skill.Value);
            }
            return 0f;
        }

        public float GetSkillCritChance(SkillType skill)
        {
            switch (skill)
            {
                case SkillType.Forestry: return GetStat(CharacterStatType.ForestryCritChance);
                case SkillType.Carpentry: return GetStat(CharacterStatType.CarpentryCritChance);
                case SkillType.Masonry: return GetStat(CharacterStatType.MasonryCritChance);
                case SkillType.Mining: return GetStat(CharacterStatType.MiningCritChance);
                case SkillType.Smithing: return GetStat(CharacterStatType.SmithingCritChance);
                case SkillType.Scholar: return GetStat(CharacterStatType.ScholarCritChance);
                case SkillType.Leatherworking: return GetStat(CharacterStatType.LeatherworkingCritChance);
                case SkillType.Hunting: return GetStat(CharacterStatType.HuntingCritChance);
                case SkillType.Tailoring: return GetStat(CharacterStatType.TailoringCritChance);
                case SkillType.Farming: return GetStat(CharacterStatType.FarmingCritChance);
                case SkillType.Fishing: return GetStat(CharacterStatType.FishingCritChance);
                case SkillType.Foraging: return GetStat(CharacterStatType.ForagingCritChance);
                default: return 0f;
            }
        }

    }
}