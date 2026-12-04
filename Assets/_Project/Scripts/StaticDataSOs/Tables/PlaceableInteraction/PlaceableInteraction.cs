using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;

namespace BitCraft.StaticData
{
    public class PlaceableInteraction : StaticDataScriptableObject<PlaceableInteractionDesc>
    {
        [StaticDataFilterable, Required]
        public Placeable placeable;

        public string verbPhrase;

        public List<SecondaryKnowledge> requiredKnowledges;

        public List<SecondaryKnowledge> blockingKnowledges;

        [StaticDataFilterable]
        public List<InputStack> consumedStacks;

        [StaticDataFilterable]
        public List<Stack> outputStacks;

        [StaticDataFilterable, BoxGroup("On Destroy"), LabelText("Item/Cargo Yield")]
        [InfoBox("Granted once when this interaction destroys the placeable. Quantities are not multiplied by damage dealt.")]
        public List<Stack> onDestroyYieldItems;

        [StaticDataFilterable]
        public List<ToolAndTier> toolRequirements;

        [StaticDataFilterable]
        public List<SkillAndLevel> levelRequirements;

        public ExpPerProgress experiencePerProgress;

        public float timeRequirement;

        public PointGroupPicker staminaRequirement;

        public int toolDurabilityLost;

        public int range;

        public bool allowUseHands;

        public float powerMultiplier = 1f;

        [StaticDataFilterable]
        public RecipePerformancePicker recipePerformance;

        [ListDrawerSettings(ListElementLabelName = "@BitCraft.StaticData.PlaceableGrowth.Possibility.GetListLabel($property)")]
        public List<PlaceableGrowth.Possibility> onDestroyOutcomes;

        public List<PlaceableSelfBuffChance> selfBuffs;

        public override string DisplayName
            => placeable != null ? $"{placeable.DisplayName} - {verbPhrase}" : $"=== Null Placeable === - {verbPhrase}";

        protected override PlaceableInteractionDesc ToSats()
        {
            return new PlaceableInteractionDesc
            {
                Id = id,
                VerbPhrase = verbPhrase,
                PlaceableId = placeable.id,
                RequiredKnowledges = requiredKnowledges?.Select(x => x.id).ToList() ?? new List<int>(),
                BlockingKnowledges = blockingKnowledges?.Select(x => x.id).ToList() ?? new List<int>(),
                ConsumedItemStacks = consumedStacks?.Select(x => x.ToSats()).ToList() ?? new List<InputItemStack>(),
                OutputItemStacks = outputStacks?.Select(x => x.ToSats()).ToList() ?? new List<ItemStack>(),
                ToolRequirements = toolRequirements?.Select(x => x.ToSats()).ToList() ?? new List<ToolRequirement>(),
                LevelRequirements = levelRequirements?.Select(x => x.ToSats()).ToList() ?? new List<LevelRequirement>(),
                ExperiencePerProgress = experiencePerProgress?.ToSats(this) ?? new List<ExperienceStackF32>(),
                TimeRequirement = timeRequirement,
                StaminaRequirement = staminaRequirement.Points,
                ToolDurabilityLost = toolDurabilityLost,
                Range = range,
                AllowUseHands = allowUseHands,
                PowerMultiplier = powerMultiplier,
                RecipePerformanceId = recipePerformance.GetId(),
                ToolMeshIndex = StaticDataHelper.GetToolMeshIndexWithDefault(toolRequirements, recipePerformance.obj),
                OnDestroyYield = onDestroyYieldItems?.Select(stack => stack.ToSats()).ToList() ?? new List<ItemStack>(),
                OnDestroyOutcomes = onDestroyOutcomes?.Select(outcome => outcome.ToSats()).ToList() ?? new List<PlaceableGrowthOutcomeV2>(),
                SelfBuffs = selfBuffs?.Select(x => x.ToSats()).ToList() ?? new List<BitCraft.Spacetime.PlaceableSelfBuffChance>(),
            };
        }

        public override Action<List<PlaceableInteractionDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportPlaceableInteractionDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_placeable_interaction_desc";
        }

        public override object GetPrimaryKey(PlaceableInteractionDesc sat)
        {
            return sat.Id;
        }

        [Serializable]
        public class ExpPerProgress : ExperiencePerProgress<PlaceableInteraction>
        {
            public override int CalculateTier(PlaceableInteraction recipe)
            {
                return recipe.placeable != null ? recipe.placeable.tier : -1;
            }

            public override float CalculateDefaultExp(int tier)
            {
                return tier switch
                {
                    1 => 1.5f,
                    2 => 1.725f,
                    3 => 1.98f,
                    4 => 2.28f,
                    5 => 2.62f,
                    6 => 3.02f,
                    _ => 0.0f,
                };
            }
        }
    }
}
