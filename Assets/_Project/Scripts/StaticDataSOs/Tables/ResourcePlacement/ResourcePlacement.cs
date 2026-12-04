using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;

namespace BitCraft.StaticData
{
    public class ResourcePlacement : StaticDataScriptableObject<ResourcePlacementRecipeDesc>
    {
        [StaticDataFilterable, Required]
        public Resource builtResource;

        public List<InputStack> consumedStacks;

        public float timeRequired;

        public PointGroupPicker staminaRequired;

        public int requiredPavingTier;

        public int actionsRequired;

        public int requiredInteriorTier;

        [StaticDataFilterable]
        public List<SkillAndLevel> levelsRequired;

        [StaticDataFilterable]
        public List<ToolAndTier> toolsRequired;

        [StaticDataFilterable]
        public List<SkillAndExperienceGroup> experiencePerProgress;

        public List<SecondaryKnowledge> discoveryTriggers;

        public List<SecondaryKnowledge> requiredKnowledges;

        public List<ClaimTech> requiredClaimTechs;

        public List<Biome> requiredBiomes;

        public int fullDiscoveryScore;

        [StaticDataFilterable]
        public RecipePerformancePicker recipePerformance;

        public override string DisplayName => builtResource != null ? builtResource.DisplayName : "=== Null Resource ===";

        protected override ResourcePlacementRecipeDesc ToSats()
        {
            return new ResourcePlacementRecipeDesc
            {
                Id = id,
                Name = builtResource.DisplayName,
                TimeRequirement = timeRequired,
                StaminaRequirement = staminaRequired.Points,
                ConsumedResource = 0, // This doesn't make sense. The parsing on the server populates this with InputBuilding Id, and it's never used.
                RequiredInteriorTier = requiredInteriorTier,
                LevelRequirements = levelsRequired?.Select(x => x.ToSats()).ToList() ?? new List<LevelRequirement>(),
                ToolRequirements = toolsRequired?.Select(x => x.ToSats()).ToList() ?? new List<ToolRequirement>(),
                ConsumedItemStacks = consumedStacks?.Where(s => s.type == ItemType.Item).
                    Select(s => s.ToSats()).ToList() ?? new List<InputItemStack>(),
                ConsumedCargoStacks = consumedStacks?.Where(s => s.type == ItemType.Cargo).
                    Select(s => s.ToSats()).ToList() ?? new List<InputItemStack>(),
                ExperiencePerProgress = experiencePerProgress?.Select(x => x.ToSats()).ToList() ?? new List<ExperienceStackF32>(),
                DiscoveryTriggers = discoveryTriggers?.Select(x => x.id).ToList() ?? new List<int>(),
                RequiredKnowledges = requiredKnowledges?.Select(x => x.id).ToList() ?? new List<int>(),
                RequiredClaimTechIds = requiredClaimTechs?.Select(x => x.id).ToList() ?? new List<int>(0),
                RequiredBiomes = requiredBiomes?.Select(x => x.biomeType).ToList() ?? new List<Spacetime.Biome>(),
                FullDiscoveryScore = fullDiscoveryScore,
                ToolMeshIndex = StaticDataHelper.GetToolMeshIndexWithDefault(toolsRequired, recipePerformance.obj),
                ResourceDescriptionId = builtResource.id,
                RequiredPavingTier = requiredPavingTier > 0 ? requiredPavingTier : -1,
                ActionsRequired = actionsRequired,
                RecipePerformanceId = recipePerformance.GetId()
            };
        }

        public override Action<List<ResourcePlacementRecipeDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportResourcePlacementRecipeDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_resource_placement_recipe_desc";
        }

        public override object GetPrimaryKey(ResourcePlacementRecipeDesc sat)
        {
            return sat.Id;
        }
    }
}