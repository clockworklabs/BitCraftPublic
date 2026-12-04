using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class Terraform : StaticDataScriptableObject<TerraformRecipeDesc>
    {
        [StaticDataFilterable]
        public short difference;

        public int actionsCount;

        [InlineProperty, StaticDataFilterable]
        public ToolAndTier toolRequirement;

        public int staminaPerAction;

        [Unit(Units.Second)]
        public float timePerAction;

        [ListDrawerSettings(ListElementLabelName = "GetListLabel")]
        public List<StackAndChance> outputStacks = new();

        [StaticDataFilterable]
        public RecipePerformancePicker recipePerformance;

        protected override bool ShowIdInInspector => false;
        public override string DisplayName => difference.ToString();

        protected override TerraformRecipeDesc ToSats()
        {
            return new TerraformRecipeDesc
            {
                Difference = difference,
                ActionsCount = actionsCount,
                ToolRequirement = toolRequirement.ToSats(),
                StaminaPerAction = staminaPerAction,
                TimePerAction = timePerAction,
                ToolMeshIndex = StaticDataHelper.GetToolMeshIndexWithDefault(toolRequirement.Tool, recipePerformance.obj),
                RecipePerformanceId = recipePerformance.GetId(),
                OutputItemStacks = outputStacks?.Select(s => s.ToSats()).ToList() ?? new List<ProbabilisticItemStack>(),
            };
        }

        public override Action<List<TerraformRecipeDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportTerraformRecipeDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_terraform_recipe_desc";
        }

        public override object GetPrimaryKey(TerraformRecipeDesc sat)
        {
            return sat.Difference;
        }

    }
}