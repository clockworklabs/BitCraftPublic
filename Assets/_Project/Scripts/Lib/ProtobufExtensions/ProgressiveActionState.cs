using BitCraft.UI.Randy;
using System.Collections.Generic;
using UnityEngine;

namespace BitCraft.Spacetime
{
    public partial class ProgressiveActionState
    {
        public static ProgressiveActionState Get(ulong EntityId)
        {
            return SpacetimeService.conn.Db.ProgressiveActionState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out ProgressiveActionState result)
        {
            result = SpacetimeService.conn.Db.ProgressiveActionState.EntityId.Find(EntityId);
            return result != null;
        }

        public bool IsEmpty() => OwnerEntityId <= 0 && Progress <= 0 && RecipeId <= 0;

        public bool IsClaimable()
        {
            if (IsEmpty() || !CraftingRecipeDesc.TryGet(RecipeId, out var recipe))
            {
                return false;
            }

            return Progress >= recipe.ActionsRequired * CraftCount && OwnerEntityId == Player.Local.EntityId;
        }

        public ProgressiveActionStatus GetStatus()
        {
            if (RecipeId <= 0 || !CraftingRecipeDesc.TryGet(RecipeId, out var recipe))
            {
                return ProgressiveActionStatus.None;
            }
            if (Progress >= recipe.ActionsRequired * CraftCount)
            {
                return ProgressiveActionStatus.Completed;
            }
            if (IsInactive())
            {
                return ProgressiveActionStatus.Suspended;
            }
            return ProgressiveActionStatus.Active;
        }

        private static int EstimatedActionCount(ToolDesc tool, SkillType? skill, int effortLeft)
        {
            // Power per action
            var toolPower = tool?.Power ?? 1;
            var professionPower = CharacterStatsState.StatSkillPower(Player.LocalEntityId, skill);

            var critPower = CharacterStatsState.StatSkillCritChance(Player.LocalEntityId, skill) * CharacterStatsState.StatSkillCritMultiplier(Player.LocalEntityId, skill);
            var averagePower = toolPower + professionPower + critPower;
            return Mathf.CeilToInt(effortLeft / averagePower);
        }

        private static float EstimatedTime(ToolDesc tool, SkillType? skill, int effortLeft, float actionTime, float allProfessionsSpeedBuff)
        {
            // Time spent per action
            var actionSpeed = CharacterStatsState.StatSkillSpeed(Player.LocalEntityId, skill) + (allProfessionsSpeedBuff - 1f);
            var updatedActionTime = actionTime / actionSpeed;
            return EstimatedActionCount(tool, skill, effortLeft) * updatedActionTime;
        }

        public static float EstimatedTime(CraftingRecipeDesc craftingRecipe, int craftCount, int progress)
        {
            var tool = RecipeUtils.GetToolOverride(craftingRecipe.ToolRequirements, Player.Local);
            var skill = craftingRecipe.GetSkillType();
            var actionTime = craftingRecipe.TimeRequirement;
            var totalEffort = craftingRecipe.ActionsRequired * craftCount - progress;
            var allProfessionsSpeedBuff = SpacetimeService.conn.Db.CharacterStatsState.EntityId.Find(Player.LocalEntityId).GetStat(CharacterStatType.CraftingSpeed);

            return EstimatedTime(tool, skill, totalEffort, actionTime, allProfessionsSpeedBuff);
        }

        private static float EstimatedTime(List<ToolRequirement> toolRequirements, List<ExperienceStackF32> experiencePerProgress, float timeRequirement, int totalActionsRequired, int progress, float allProfessionsSpeedBuff)
        {
            var tool = RecipeUtils.GetToolOverride(toolRequirements, Player.Local);
            SkillType? skill = null;
            if (experiencePerProgress.Count > 0)
            {
                skill = (SkillType)experiencePerProgress[0].SkillId;
                if (skill == SkillType.Any)
                {
                    skill = null;
                }
            }
            var actionTime = timeRequirement;
            var totalEffort = totalActionsRequired - progress;
            return EstimatedTime(tool, skill, totalEffort, actionTime, allProfessionsSpeedBuff);

        }

        public static float EstimatedTime(ConstructionRecipeDesc recipe, int progress)
        {
            var allProfessionsSpeedBuff = SpacetimeService.conn.Db.CharacterStatsState.EntityId.Find(Player.LocalEntityId).GetStat(CharacterStatType.BuildingSpeed);
            return EstimatedTime(recipe.ToolRequirements, recipe.ExperiencePerProgress, recipe.TimeRequirement, recipe.ActionsRequired, progress, allProfessionsSpeedBuff);
        }

        public static float EstimatedTime(ResourcePlacementRecipeDesc recipe, int progress)
        {
            var allProfessionsSpeedBuff = SpacetimeService.conn.Db.CharacterStatsState.EntityId.Find(Player.LocalEntityId).GetStat(CharacterStatType.BuildingSpeed);
            return EstimatedTime(recipe.ToolRequirements, recipe.ExperiencePerProgress, recipe.TimeRequirement, recipe.ActionsRequired, progress, allProfessionsSpeedBuff);
        }

        public static float EstimatedTime(ExtractionRecipeDesc recipe, int progress)
        {
            // Progress here is already the amount of health left for the resource
            var allProfessionsSpeedBuff = SpacetimeService.conn.Db.CharacterStatsState.EntityId.Find(Player.LocalEntityId).GetStat(CharacterStatType.GatheringSpeed);
            return EstimatedTime(recipe.ToolRequirements, recipe.ExperiencePerProgress, recipe.TimeRequirement, progress, 0, allProfessionsSpeedBuff);
        }

        public static float EstimatedTime(PlaceableInteractionDesc recipe, int progress)
        {
            // Progress here is already the amount of health left for the placeable
            var tool = RecipeUtils.GetToolOverride(recipe.ToolRequirements, Player.Local);
            var stats = SpacetimeService.conn.Db.CharacterStatsState.EntityId.Find(Player.LocalEntityId);
            return EstimatedActionCount(tool, recipe.GetSkillType(), progress) * recipe.GetActionDuration(stats);
        }


        public bool IsInactive() => ((ulong)ServerTime.CurrentTime + 999) * 1000 >= (ulong)LockExpiration.MicrosecondsSinceUnixEpoch; // +999 ms for rounding and timestamp inaccuracy
        public float GetSecondsUntilInactive() => ((long)(LockExpiration.MicrosecondsSinceUnixEpoch / 1000) - ServerTime.CurrentTime) * 0.001f;
    }
}
