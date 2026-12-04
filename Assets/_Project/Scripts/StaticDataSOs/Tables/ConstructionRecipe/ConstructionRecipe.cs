using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;

namespace BitCraft.StaticData
{
    public class ConstructionRecipe : StaticDataScriptableObject<ConstructionRecipeDesc>
    {
        [StaticDataFilterable, RenameAssetField]
        public string recipeName;

        [StaticDataFilterable, Required]
        public Building builtBuilding;

        public float timeRequirement;

        public PointGroupPicker staminaRequirement;

        public int actionsRequired;

        public int requiredInteriorTier;

        [StaticDataFilterable]
        public List<InputStack> inputStacks;

        public int consumedEmpireCurrency;

        [StaticDataFilterable]
        public List<SkillAndLevel> skillRequirements;

        [StaticDataFilterable]
        public List<ToolAndTier> toolRequirements;

        [StaticDataFilterable]
        public List<SkillAndExperienceGroup> experiencePerProgress;

        public List<SecondaryKnowledge> discoveryTriggers;

        public List<SecondaryKnowledge> requiredKnowledges;

        public List<ClaimTech> requiredClaimTechs;

        public int fullDiscoveryScore;

        [StaticDataFilterable]
        public RecipePerformancePicker recipePerformance;

        [InfoBox("Note that any value at 0 or below gets sent as -1 to the server, because that's how it used to work.")]
        public int requiredPavingTier;

        public Building consumedBuilding;
        public bool instantlyBuilt;

        public override string DisplayName => recipeName;

        protected override ConstructionRecipeDesc ToSats()
        {
            return new ConstructionRecipeDesc
            {
                Id = id,
                Name = builtBuilding.DisplayName,
                TimeRequirement = timeRequirement,
                StaminaRequirement = staminaRequirement.Points,
                ConsumedBuilding = consumedBuilding != null ? consumedBuilding.id : 0,
                RequiredInteriorTier = requiredInteriorTier,
                LevelRequirements = skillRequirements != null ?
                    skillRequirements.Select(s => s.ToSats()).ToList() : new List<LevelRequirement>(),
                ToolRequirements = toolRequirements != null ?
                    toolRequirements.Select(t => t.ToSats()).ToList() : new List<ToolRequirement>(),
                ConsumedItemStacks = inputStacks != null ?
                    inputStacks.Where(s => s.type == ItemType.Item).Select(s => s.ToSats()).ToList()
                : new List<InputItemStack>(),
                ConsumedCargoStacks = inputStacks != null ?
                    inputStacks.Where(s => s.type == ItemType.Cargo).Select(s => s.ToSats()).ToList()
                    : new List<InputItemStack>(),
                ConsumedShards = consumedEmpireCurrency,
                ExperiencePerProgress = experiencePerProgress != null ?
                    experiencePerProgress.Select(e => e.ToSats()).ToList() : new List<ExperienceStackF32>(),
                DiscoveryTriggers = discoveryTriggers != null ?
                    discoveryTriggers.Select(k => k.id).ToList() : new List<int>(),
                RequiredKnowledges = requiredKnowledges != null ?
                    requiredKnowledges.Select(k => k.id).ToList() : new List<int>(),
                RequiredClaimTechIds = requiredClaimTechs?.Select(k => k.id).ToList() ?? new List<int>(0),
                FullDiscoveryScore = fullDiscoveryScore,
                ToolMeshIndex = StaticDataHelper.GetToolMeshIndexWithDefault(toolRequirements, recipePerformance.obj),
                BuildingDescriptionId = builtBuilding.id,
                RequiredPavingTier = requiredPavingTier > 0 ? requiredPavingTier : -1,
                ActionsRequired = actionsRequired,
                InstantlyBuilt = instantlyBuilt,
                RecipePerformanceId = recipePerformance.GetId()
            };
        }

        public override Action<List<ConstructionRecipeDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportConstructionRecipeDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_construction_recipe_desc";
        }

        public override object GetPrimaryKey(ConstructionRecipeDesc sat)
        {
            return sat.Id;
        }

    }
}