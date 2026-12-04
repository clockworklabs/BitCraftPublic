using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Internationalization;
using UnityEngine;

namespace BitCraft.Spacetime
{
    public partial class AchievementDesc : IComparable<AchievementDesc>
    {
        public static IEnumerable<AchievementDesc> Enumerator => SpacetimeService.conn.Db.AchievementDesc.Iter();

        public int PrimaryKey => Id;


        public static AchievementDesc Get(int id) => SpacetimeService.conn.Db.AchievementDesc.Id.Find(id);
        public static bool TryGet(int id, out AchievementDesc result)
        {
            result = Get(id);
            return result != null;
        }
        // Note: Only used in cheats and linking via chat. If this becomes part of a hot loop, we might want to index it on the server to get a matching index on client.
        public static AchievementDesc GetByName(string name, Language language = null) => Enumerator.FirstOrDefault(x => string.Equals(I18N.Get(x.Name, language), name, StringComparison.OrdinalIgnoreCase));
        public static bool TryGetByName(string name, out AchievementDesc result) => TryGetByName(name, null, out result);
        public static bool TryGetByName(string name, Language language, out AchievementDesc result)
        {
            result = GetByName(name, language);
            return result != null;
        }

        public bool IsSkillBased() => SkillId != 0;
        public bool IsDiscoveriesBased() => !IsSkillBased();

        public int CompareTo(AchievementDesc other)
        {
            if (other == null)
            {
                return -1;
            }

            if (IsSkillBased() && other.IsSkillBased())
            {
                var level = Player.Local.State.LevelInSkill(SkillId);
                var otherLevel = Player.Local.State.LevelInSkill(other.SkillId);
                var levelProgress = level / (float)SkillLevel;
                var otherLevelProgress = otherLevel / (float)other.SkillLevel;

                if (!Mathf.Approximately(levelProgress, otherLevelProgress))
                {
                    return otherLevelProgress.CompareTo(levelProgress);
                }
            }

            var completion = GetCompletion();
            var otherCompletion = other.GetCompletion();
            if (!Mathf.Approximately(completion, otherCompletion))
            {
                return otherCompletion.CompareTo(completion);
            }

            var points = PointsReward;
            var otherPoints = other.PointsReward;
            if (points != otherPoints)
            {
                return otherPoints.CompareTo(points);
            }

            return string.Compare(Name, other.Name, StringComparison.Ordinal);
        }

        public static float Progress(List<int> achievementIds, int skillId, int skillLevel, int skillLevelRequired, int discoveriesCount, int discoveriesNeeded, int chunksCount, int chunksNeeded, int chunksPctNeeded)
        {
            var count = 0f;
            var total = 0;
            var worldAchievementChunkCount = RegionExplorationInfo.AchievementWorldChunkCount;

            var skillBased = skillId > 0 && skillLevelRequired > 0;
            var discoveriesBased = discoveriesNeeded > 0;
            var chunkBased = chunksNeeded > 0 || chunksPctNeeded > 0;

            // We assume that a single-achievement requisite means a sequence of achievements, therefore
            // it won't be counted for progress
            if (achievementIds.Count > 1)
            {
                foreach (var id in achievementIds)
                {
                    count += Discovery.AcquiredAchievement(id) ? 1f : 0f;
                }
                total += achievementIds.Count;
            }


            if (skillBased)
            {
                count += skillLevel >= skillLevelRequired
                    ? 1
                    : discoveriesBased
                        ? 0
                        : skillLevel / (float)skillLevelRequired;
                total += 1;
            }
            if (discoveriesBased)
            {
                count += discoveriesCount;
                total += discoveriesNeeded;
            }

            if (chunkBased)
            {
                if (chunksNeeded > 0)
                {
                    count += chunksCount;
                    total += chunksNeeded;
                }
                if (chunksPctNeeded > 0)
                {
                    count += worldAchievementChunkCount > 0
                        ? (int)(chunksCount * 100f / worldAchievementChunkCount)
                        : 0;
                    total += chunksPctNeeded;
                }
            }

            if (total <= 0)
            {
                return 0;
            }
            return count >= total ? 1 : count / total;
        }

        public float GetCompletion()
        {
            if (!ExperienceState.TryGet(Player.LocalEntityId, out var experienceState)) return 0;
            var experienceStacks = experienceState.ExperienceStacks;

            var level = 0;
            if (IsSkillBased())
            {
                if (SkillLevel <= 0)
                {
                    return 1;
                }
                foreach (var stack in experienceStacks)
                {
                    if (stack.SkillId != SkillId) continue;
                    level = stack.Level;
                    break;
                }
            }

            var count = 0;

            // We assume that a single-achievement requisite means a sequence of achievements, therefore
            // it won't be counted for progress
            if (Requisites.Count > 1)
            {
                foreach (var reqAchievement in Requisites)
                {
                    count += Discovery.AcquiredAchievement(reqAchievement) ? 1 : 0;
                }
            }

            var itemsRequired = ItemDisc?.Count ?? 0;
            if (itemsRequired > 0)
            {
                foreach (var id in ItemDisc)
                {
                    if (Discovery.AcquiredItem(id))
                    {
                        count += 1;
                    }
                }
            }
            var cargosRequired = CargoDisc?.Count ?? 0;
            if (cargosRequired > 0)
            {
                foreach (var id in CargoDisc)
                {
                    if (Discovery.AcquiredCargo(id))
                    {
                        count += 1;
                    }
                }
            }
            var resourcesRequired = ResourceDisc?.Count ?? 0;
            if (resourcesRequired > 0)
            {
                foreach (var id in ResourceDisc)
                {
                    if (Discovery.AcquiredCargo(id))
                    {
                        count += 1;
                    }
                }
            }
            var recipesRequired = CraftingDisc?.Count ?? 0;
            if (recipesRequired > 0)
            {
                foreach (var id in CraftingDisc)
                {
                    if (Discovery.DiscoveredCrafting(id))
                    {
                        count += 1;
                    }
                }
            }
            var chunksCount = SpacetimeService.conn.Db.ExplorationChunksStateV2.EntityId.Find(Player.LocalEntityId)?.AchievementExploredChunksCount ?? 0;
            var discoveriesNeeded = itemsRequired + cargosRequired + resourcesRequired + recipesRequired;
            return Progress(Requisites, SkillId, level, SkillLevel, count, discoveriesNeeded, chunksCount, ChunksDiscovered, (int)(100f * PctChunksDiscovered));
        }
    }
}