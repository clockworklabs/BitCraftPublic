using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using BitCraft.Internationalization;

namespace BitCraft.Spacetime
{
    public partial class EnemyDesc
    {
        public static IEnumerable<EnemyDesc> Enumerator => SpacetimeService.conn.Db.EnemyDesc.Iter();

        public int PrimaryKey => EnemyType;

        public static EnemyDesc Get(EnemyType type)
        {
            return SpacetimeService.conn.Db.EnemyDesc.EnemyType.Find((int)type);
        }
        public static bool TryGet(EnemyType type, out EnemyDesc result)
        {
            result = Get(type);
            return result != null;
        }
        // Note: Only used in cheats and linking via chat. If this becomes part of a hot loop, we might want to index it on the server to get a matching index on client.
        public static EnemyDesc GetByName(string name, Language language = null) => Enumerator.FirstOrDefault(x => string.Equals(I18N.Get(x.Name, language), name, StringComparison.OrdinalIgnoreCase));
        public static bool TryGetByName(string name, out EnemyDesc result) => TryGetByName(name, null, out result);
        public static bool TryGetByName(string name, Language language, out EnemyDesc result)
        {
            result = GetByName(name, language);
            return result != null;
        }

        public static string GetDetails(EnemyType type, int count = 0) => GetDetails(Get(type), count);

        // TODO: Get from static data!
        public static string[] GetLocations(EnemyDesc enemy)
        {
            if (enemy == null)
            {
                return null;
            }

            var biomes = SpacetimeService.conn.Db.EnemyAiParamsDesc.Iter().Select(ai =>
           {
               if ((int)ai.EnemyType == enemy.EnemyType)
               {
                   return BiomeDesc.Get(ai.Biome).Name;
               }
               return null;
           }).Where(s => !string.IsNullOrEmpty(s)).ToArray();

            if (biomes.Length == 0)
            {
                return new string[] { "Unknown" };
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
            return $"{{0}}\nMax Health: {{1}}|~{enemy_desc.Description}|~{enemy.MaxHealth}";
        }

        public enum BehaviorType { Neutral, Passive, Aggressive }

        public BehaviorType Behavior
        {
            get
            {
                if (AttackLevel > 0)
                {
                    return BehaviorType.Aggressive;
                }
                /*

                if (AggroRange == 0 && DeaggroRange > 0)
                {
                    return BehaviorType.Neutral;
                }
                */

                return BehaviorType.Passive;
            }
        }

        /*
        public static EnemyDesc FilterByType(EnemyType type)//DAB Note: remove this when STDB fixes this bug
        {
            return Query(a => a.EnemyType == type).FirstOrDefault();
        }
        */

        public float AggroRange => DayNightCycle.IsDay ? DaytimeAggroRange : NighttimeAggroRange;

        public float DetectRange => DayNightCycle.IsDay ? DaytimeDetectRange : NighttimeDetectRange;

        public float DeaggroRange => DayNightCycle.IsDay ? DaytimeDeaggroRange : NighttimeDeaggroRange;

    }
}