using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class ItemConversionRecipe : StaticDataScriptableObject<ItemConversionRecipeDesc>
    {
        [StaticDataFilterable, RenameAssetField]
        public string recipeName;

        public uint timeCost;

        public uint staminaCost;

        public int locationContext;

        public string stringContext;

        [InlineProperty, StaticDataFilterable]
        public Stack outputItem;

        public List<Stack> inputItems;

        [StaticDataFilterable]
        public ToolAndTier requiredTool;

        public bool allowUseHands;

        [StaticDataFilterable]
        public RecipePerformancePicker recipePerformance;

        public override string DisplayName => recipeName;

        protected override ItemConversionRecipeDesc ToSats()
        {
            return new ItemConversionRecipeDesc
            {
                Id = id,
                Name = recipeName,
                TimeCost = timeCost,
                StaminaCost = staminaCost,
                LocationContext = locationContext,
                StringContext = stringContext,
                OutputItem = outputItem.ToSats(),
                InputItems = inputItems.Select(s => s.ToSats()).ToList(),
                RequiredEquipmentId = requiredTool.ToolId,
                RequiredEquipmentTier = requiredTool.Tier,
                AllowUseHands = allowUseHands,
                RecipePerformanceId = recipePerformance.GetId()
            };
        }

        public override Action<List<ItemConversionRecipeDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportItemConversionRecipeDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_item_conversion_recipe_desc";
        }

        public override object GetPrimaryKey(ItemConversionRecipeDesc sat)
        {
            return sat.Id;
        }

    }
}