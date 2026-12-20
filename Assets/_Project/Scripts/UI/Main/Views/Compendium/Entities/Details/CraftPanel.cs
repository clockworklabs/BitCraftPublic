using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private sealed partial class InteractionIndex
        {
            private IEnumerable<object> AddCraftPanels(BuildingDesc[] buildings)
            {
                var stationsByRequirement = new Dictionary<(int Type, int Tier, bool Passive, bool Refine, bool Cargo), RelatedEntity[]>();

                foreach (var recipe in CraftingRecipeDesc.Enumerator)
                {
                    yield return null;
                    Add(recipe.IsPassive ? "Passive crafting" : "Craft", Inputs(recipe.ConsumedItemStacks), Outputs(recipe.CraftedItemStacks),
                        Stations(recipe),
                        visible: () => recipe.IsVisibleInCompendium(), order: 20, craftingRecipe: recipe,
                        recipeRequirements: CraftingRequirements(recipe));
                }

                RelatedEntity[] Stations(CraftingRecipeDesc recipe)
                {
                    var type = recipe.BuildingRequirement?.BuildingType ?? 0;
                    var tier = recipe.BuildingRequirement?.Tier ?? 0;
                    var refine = recipe.IsPassive && recipe.CraftedItemStacks.Count > 0;
                    var cargo = refine && recipe.CraftedItemStacks[0].ItemType == ItemType.Cargo;
                    var key = (type, tier, recipe.IsPassive, refine, cargo);
                    if (stationsByRequirement.TryGetValue(key, out var cached)) return cached;

                    var stations = type != 0
                        ? buildings.Where(building => building.FulfillsFunction(type, tier))
                        : recipe.IsPassive ? buildings : Enumerable.Empty<BuildingDesc>();
                    if (refine)
                        stations = stations.Where(building => building.Functions.Any(function => function.ConcurrentCraftsPerPlayer > 0)
                            && building.Functions.Any(function => cargo ? function.RefiningCargoSlots > 0 : function.RefiningSlots > 0));
                    return stationsByRequirement[key] = stations.Select(building => Building(building.Id)).ToArray();
                }
            }

            private IEnumerable<RecipeRequirement> CraftingRequirements(CraftingRecipeDesc recipe)
            {
                var station = recipe.BuildingRequirement;
                if (station != null && station.BuildingType != 0 && connection.Db.BuildingTypeDesc.Id.Find(station.BuildingType) is { } building)
                    yield return new RecipeRequirement(TierName(station.Tier, building.Name), BasicIcons.House);
                else if (recipe.IsPassive)
                    yield return new RecipeRequirement("Requires a refining station", BasicIcons.House);

                var tool = recipe.IsPassive ? null : recipe.ToolRequirements.FirstOrDefault();
                foreach (var requirement in SkillAndToolRequirements(recipe.LevelRequirements, tool, recipe.AllowUseHands))
                    yield return requirement;

                if (recipe.IsPassive && recipe.TimeRequirement > 0)
                    yield return new RecipeRequirement($"{{0}} crafting time|~{TimeFormat.Short(recipe.TimeRequirement)}", BasicIcons.Timer);

                foreach (var knowledge in Restrictions(knowledge: recipe.RequiredKnowledges))
                    yield return new RecipeRequirement(knowledge);
            }
        }

        private static IEnumerable<RelatedEntity> CraftingOutputs(Interaction row)
        {
            var listOutputs = new List<ItemListOutput>();
            foreach (var stack in row.CraftingRecipe.CraftedItemStacks)
            {
                if (stack.ItemType == ItemType.Item && ItemDesc.TryGet(stack.ItemId, out var item)
                    && ItemListDesc.TryReduceList(item.ItemListId, true, listOutputs))
                {
                    foreach (var output in listOutputs)
                    {
                        var type = output.type == ItemType.Cargo ? EntityType.Cargo : EntityType.Item;
                        if (row.Outputs.Any(entity => entity.Type == type && entity.Id == output.id))
                            yield return new RelatedEntity(type, output.id, output.quantity.GetValueOrDefault());
                    }
                }
                else
                {
                    var type = stack.ItemType == ItemType.Cargo ? EntityType.Cargo : EntityType.Item;
                    if (row.Outputs.Any(entity => entity.Type == type && entity.Id == stack.ItemId))
                        yield return new RelatedEntity(type, stack.ItemId, stack.Quantity);
                }
            }
        }
    }
}