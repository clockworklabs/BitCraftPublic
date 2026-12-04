using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

namespace BitCraft.StaticData
{
    public partial class Crafting : StaticDataScriptableObject<CraftingRecipeDesc>
    {
        [Required]
        [InlineProperty, StaticDataFilterable, BoxGroup("Outputs"),
         ListDrawerSettings(ListElementLabelName = "ToString")]
        public List<Stack> output;

        [BoxGroup("Outputs")]
        public List<SecondaryKnowledge> discoveryTriggers;

        [BoxGroup("Outputs")]
        [Tooltip("Each buff independently rolls its chance whenever a crafting hit makes progress.")]
        public List<PlaceableSelfBuffChance> selfBuffs;

        [BoxGroup("Outputs"), LabelText("Experience per Progress")]
        public ExpPerProgress experiencePerProgress;

        [BoxGroup("Requirements"), ListDrawerSettings(ListElementLabelName = "ToString")]
        public List<InputStack> input;

        [BoxGroup("Requirements")]
        public int actionsRequired;

        [BoxGroup("Requirements"), Unit(Units.Second)]
        public float timeRequired;

        [BoxGroup("Requirements"), InlineButton("DetermineStamina", ShowIf = "@this.staminaRequired.pointGroup == null")]
        public PointGroupPicker staminaRequired;

        public int toolDurabilityLost;

        [HideLabel, InlineProperty, BoxGroup("Requirements"), StaticDataFilterable]
        public BuildingTypeAndTier buildingRequired;

        [BoxGroup("Requirements"), StaticDataFilterable]
        public List<SkillAndLevel> levelsRequired;

        [BoxGroup("Requirements"), StaticDataFilterable]
        public List<ToolAndTier> toolsRequired;

        [BoxGroup("Requirements")]
        public ClaimTech requiredClaimTech;

        [BoxGroup("Requirements")]
        public List<SecondaryKnowledge> blockingKnowledges;
        [BoxGroup("Requirements")]
        public bool hideWithBlockingKnowledges;

        [BoxGroup("Requirements")]
        public List<SecondaryKnowledge> requiredKnowledges;
        [BoxGroup("Requirements")]
        public bool hideWithoutRequiredKnowledge;

        [StaticDataFilterable]
        public string actionName;

        [StaticDataFilterable]
        public bool isPassive;

        [StaticDataFilterable]
        public bool allowUseHands;

        public int fullDiscoveryScore;

        [DisableIf(nameof(isPassive)), StaticDataFilterable]
        public RecipePerformancePicker recipePerformance;

        public string editorDisplayName;

        [StaticDataFilterable]
        public bool showInProgression;

        public bool IsRerollRecipe => actionName?.StartsWith("Recraft") ?? false;
        public bool IsScrapRecipe => actionName?.StartsWith("Scrap") ?? false;
        public bool IsCraftRecipe => actionName?.StartsWith("Craft") ?? false;

        public override string DisplayName
        {
            get
            {
                if (!string.IsNullOrEmpty(editorDisplayName))
                {
                    return editorDisplayName;
                }
                return output is { Count: > 0 } ? output[0].NameNoQuantity() : "=== No Output ===";
            }
        }


        protected override CraftingRecipeDesc ToSats()
        {
            return new CraftingRecipeDesc
            {
                Id = id,
                Name = actionName,
                TimeRequirement = timeRequired,
                StaminaRequirement = staminaRequired.Points,
                ToolDurabilityLost = toolDurabilityLost,
                BuildingRequirement = buildingRequired.ToSats(),
                LevelRequirements =
                    levelsRequired?.Select(s => s.ToSats()).ToList() ?? new List<LevelRequirement>(),
                ToolRequirements = toolsRequired?.Select(t => t.ToSats()).ToList() ?? new List<ToolRequirement>(),
                ConsumedItemStacks = input?.Select(s => s.ToSats()).ToList() ?? new List<InputItemStack>(),
                DiscoveryTriggers = discoveryTriggers?.Select(s => s.id).ToList() ?? new List<int>(),
                RequiredClaimTechId = requiredClaimTech != null ? requiredClaimTech.id : 0,
                FullDiscoveryScore = fullDiscoveryScore,
                ExperiencePerProgress = experiencePerProgress != null ? experiencePerProgress.ToSats(this) : new List<ExperienceStackF32>(),
                AllowUseHands = allowUseHands,
                CraftedItemStacks = output?.Select(s => s.ToSats()).ToList() ?? new List<ItemStack>(),
                IsPassive = isPassive,
                ActionsRequired = actionsRequired,
                ToolMeshIndex = StaticDataHelper.GetToolMeshIndexWithDefault(toolsRequired, recipePerformance.obj),
                RecipePerformanceId = recipePerformance.GetId(),
                BlockingKnowledges = blockingKnowledges != null ? blockingKnowledges.Select(s => s.id).ToList() : new List<int>(),
                HideWithBlockingKnowledges = hideWithBlockingKnowledges,
                RequiredKnowledges = requiredKnowledges != null ? requiredKnowledges.Select(s => s.id).ToList() : new List<int>(),
                HideWithoutRequiredKnowledge = hideWithoutRequiredKnowledge,
                ShowInProgression = showInProgression,
                SelfBuffs = selfBuffs?.Select(x => x.ToSats()).ToList() ?? new List<BitCraft.Spacetime.PlaceableSelfBuffChance>(),
            };
        }

        public override Action<List<CraftingRecipeDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportCraftingRecipeDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_crafting_recipe_desc";
        }

#if UNITY_EDITOR
        public void DetermineStamina()
        {
            var tier = new ExpPerProgress().CalculateTier(this);
            var pointGroupName = tier > 0 ? $"T{tier}_StaminaDrain" : "_Zero";
            var pointGroup = StaticDataHelper.LoadGlobals<PointGroup>().FirstOrDefault(p => p.name == pointGroupName);
            if (pointGroup == null)
            {
                return;
            }
            staminaRequired = new PointGroupPicker { obj = pointGroup };
        }
#endif

        public override object GetPrimaryKey(CraftingRecipeDesc sat)
        {
            return sat.Id;
        }

    }
}
