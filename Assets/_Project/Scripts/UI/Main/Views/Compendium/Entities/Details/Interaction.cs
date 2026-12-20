using System;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private readonly struct RelatedEntity
        {
            public readonly EntityType Type;
            public readonly int Id;
            public readonly QuantityRange Quantity;
            public readonly bool AllowHiddenReference;

            public RelatedEntity(EntityType type, int id, QuantityRange quantity = default, bool allowHiddenReference = false)
            {
                Type = type;
                Id = id;
                Quantity = quantity;
                AllowHiddenReference = allowHiddenReference;
            }

            public bool IsValid => Type == EntityType.Biome ? Id >= 0 && Id <= byte.MaxValue : Id > 0;
        }

        private readonly struct RecipeRequirement
        {
            public readonly string Label;
            public readonly string Icon;

            public RecipeRequirement(string label, string icon = null)
            {
                Label = label;
                Icon = icon;
            }
        }

        private readonly struct AdditionalOutput
        {
            public readonly string Label;
            public readonly RelatedEntity Entity;

            public AdditionalOutput(string label, RelatedEntity entity)
            {
                Label = label;
                Entity = entity;
            }
        }

        private enum TerrainOutputType { Paving, Pillar }

        private sealed class Interaction
        {
            public int Id;
            public string Title;
            public string Label;
            public string Note;
            public string InputHeading;
            public string OutputHeading;
            public int Order;
            public EntityDetailTab OutputTab;
            public RelatedEntity[] Inputs;
            public RelatedEntity[] Requirements;
            public RelatedEntity[] Outputs;
            public AdditionalOutput[] AdditionalOutputs;
            public (TerrainOutputType Type, int Id)? TerrainOutput;
            public string[] Restrictions;
            public Func<bool> Visible;
            public CraftingRecipeDesc CraftingRecipe;
            public RecipeRequirement[] RecipeRequirements;

            public string DisplayLabel => CraftingRecipe?.GetShortNamePhrase() ?? Label;
        }
    }
}