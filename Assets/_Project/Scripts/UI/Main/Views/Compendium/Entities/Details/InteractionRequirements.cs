using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private sealed partial class InteractionIndex
        {
            private IEnumerable<string> Restrictions(IEnumerable<LevelRequirement> levels = null,
                IEnumerable<BitCraft.Spacetime.ToolRequirement> tools = null, IEnumerable<int> knowledge = null)
            {
                if (levels != null)
                    foreach (var level in levels)
                        if (level.Level > 0 && connection.Db.SkillDesc.Id.Find(level.SkillId) is { } skill)
                            yield return $"{{0}} level {{1}}|~{skill.Name}|~{level.Level}";

                if (tools != null)
                    foreach (var tool in tools.Take(1))
                        if (connection.Db.ToolTypeDesc.Id.Find(tool.ToolType) is { } toolType)
                            yield return tool.Level > 0 ? $"{{0}} {{1}}|~{TierFormat.LongName(tool.Level)}|~{toolType.Name}" : toolType.Name;

                if (knowledge != null)
                    foreach (var id in knowledge)
                        if (connection.Db.SecondaryKnowledgeDesc.Id.Find(id) is { } requirement)
                            yield return requirement.Name;
            }

            private IEnumerable<RecipeRequirement> ProjectRequirements(IEnumerable<LevelRequirement> levels, IEnumerable<int> knowledge,
                int claimTechCount, int interiorTier, int pavingTier)
            {
                foreach (var requirement in SkillAndToolRequirements(levels, null, minimumLevel: 2))
                    yield return requirement;
                foreach (var restriction in Restrictions(knowledge: knowledge).Concat(PlacementRestrictions(interiorTier, pavingTier)))
                    yield return new RecipeRequirement(restriction);
                if (claimTechCount > 0)
                    yield return new RecipeRequirement("Requires an upgraded claim", BasicIcons.Claim);
            }

            private IEnumerable<RecipeRequirement> SkillAndToolRequirements(IEnumerable<LevelRequirement> levels,
                BitCraft.Spacetime.ToolRequirement tool, bool allowUseHands = false, int minimumLevel = 1)
            {
                foreach (var requirement in levels ?? Enumerable.Empty<LevelRequirement>())
                    if (requirement.Level >= minimumLevel && connection.Db.SkillDesc.Id.Find(requirement.SkillId) is { } skill)
                        yield return new RecipeRequirement($"Lv. {{0}} {{1}}|~{requirement.Level}|~{skill.Name}", skill.IconAssetName);

                if (tool == null) yield break;
                foreach (var requirement in RecipeToolRequirement(tool.ToolType, tool.Level))
                    yield return requirement;
                if (allowUseHands)
                    yield return new RecipeRequirement("Can use hands");
            }

            private IEnumerable<RecipeRequirement> RecipeToolRequirement(int type, int tier)
            {
                if (type != 0 && connection.Db.ToolTypeDesc.Id.Find(type) is { } tool)
                    yield return new RecipeRequirement(TierName(tier, tool.Name), BasicIcons.Tool);
            }

            private static string TierName(int tier, string name) => tier > 0 ? $"{{0}} {{1}}|~{TierFormat.LongName(tier)}|~{name}" : name;

            private IEnumerable<string> ClaimTechRequirements(IEnumerable<int> ids)
            {
                foreach (var id in ids)
                    if (connection.Db.ClaimTechDesc.Id.Find(id) is { } technology)
                        yield return technology.Name;
            }

            private static IEnumerable<string> PlacementRestrictions(int interiorTier, int pavingTier, int claimTier = 0)
            {
                if (interiorTier > 0) yield return $"Requires {{0}} interior|~{TierFormat.LongName(interiorTier)}";
                if (pavingTier > 0) yield return $"Requires {{0}} pavement|~{TierFormat.LongName(pavingTier)}";
                if (claimTier > 0) yield return $"Requires {{0}} claim|~{TierFormat.LongName(claimTier)}";
            }
        }
    }
}