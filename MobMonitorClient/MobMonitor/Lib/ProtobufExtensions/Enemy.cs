using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace BitCraft.Spacetime
{
    public partial class EnemyDesc
    {
        public static IEnumerable<EnemyDesc> Enumerator
        {
            get
            {
                return SpacetimeRegionService.Conn.Db.EnemyDesc.Iter();
            }
        }

        public EnemyType PrimaryKey => (EnemyType)EnemyType;

        public static EnemyDesc Get(EnemyType type)
        {
            return FilterByType(type);
        }

        public static bool TryGet(EnemyType type, out EnemyDesc enemy)
        {
            enemy = Get(type);
            return enemy != null;
        }

        public static string GetDetails(EnemyType type, int count = 0) => GetDetails(Get(type), count);

        public static string GetName(EnemyDesc enemy)
        {
            if (enemy == null)
            {
                return null;
            }
            return enemy.Name;
        }

        // TODO: Get from static data!
        public static string[] GetLocations(EnemyDesc enemy)
        {
            if (enemy == null)
            {
                return null;
            }

            var biomes = SpacetimeRegionService.Conn.Db.EnemyAiParamsDesc.Iter().Select(ai =>
            {
                if ((int)ai.EnemyType == enemy.EnemyType)
                {
                    return BiomeDesc.Get(ai.Biome).Name;
                }
                return null;
            }).Where(s => !string.IsNullOrEmpty(s)).ToArray();

            if (biomes.Length == 0)
            {
                return ["Unknown"];
            }
            return biomes;
        }

        public static string GetDetails(EnemyDesc enemy, int count = 0)
        {
            if (enemy == null)
            {
                return null;
            }

            var enemy_desc = Get((EnemyType)enemy.EnemyType);
            var builder = new StringBuilder($"");
            builder.AppendLine(enemy_desc.Description);
            builder.AppendLine($"Max Health: {enemy.MaxHealth}");

            return builder.ToString();
        }

        public enum BehaviorType { Neutral, Passive, Aggressive }

        public BehaviorType Behavior
        {
            get
            {
                if (AggroRange > 0)
                {
                    return BehaviorType.Aggressive;
                }

                if (AggroRange == 0 && DeaggroRange > 0)
                {
                    return BehaviorType.Neutral;
                }

                return BehaviorType.Passive;
            }
        }

        public static EnemyDesc FilterByType(EnemyType type)//DAB Note: remove this when STDB fixes this bug
        {
            return SpacetimeRegionService.Conn.Db.EnemyDesc.EnemyType.Find((int)type);
        }

        public float AggroRange => DayNightCycle.IsDay ? DaytimeAggroRange : NighttimeAggroRange;

        public float DetectRange => DayNightCycle.IsDay ? DaytimeDetectRange : NighttimeDetectRange;

        public float MaxDetectRange => Mathf.Max(DaytimeDetectRange, NighttimeDetectRange);

        public float DeaggroRange => DayNightCycle.IsDay ? DaytimeDeaggroRange : NighttimeDeaggroRange;

        public float MaxDeaggroRange => Mathf.Max(DaytimeDeaggroRange, NighttimeDeaggroRange);

    }
}

