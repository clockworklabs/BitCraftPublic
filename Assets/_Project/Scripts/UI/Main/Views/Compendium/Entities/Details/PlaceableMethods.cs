using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class PlaceableMethods : RishElement<PlaceableMethodsProps>
        {
            protected override Element Render()
            {
                var methods = new Children();
                foreach (var recipe in SpacetimeService.conn.Db.PlaceablePlacementDesc.Iter())
                {
                    if (!recipe.IsVisibleInCompendium()) continue;
                    if (MatchesPlacement(recipe)) methods.Add(CreatePlacement(recipe));
                }

                if (Props.entityType == EntityType.Placeable)
                {
                    var extractionRecipes = new RishList<int>();
                    foreach (var recipe in ExtractionRecipeDesc.Enumerator)
                    {
                        if (recipe.IsVisibleInCompendium() && MatchesExtraction(recipe)) extractionRecipes.Add(recipe.Id);
                    }
                    if (extractionRecipes.Count > 0)
                    {
                        methods.Add(ExtractContent.Create(entityType: Props.entityType, entityId: Props.entityId,
                            extractionRecipeIds: extractionRecipes, entityNavigationAction: OnEntityNavigation));
                    }

                    foreach (var recipe in SpacetimeService.conn.Db.PlaceableGrowthDesc.Iter())
                    {
                        if (MatchesGrowth(recipe)) methods.Add(CreateGrowth(recipe));
                    }
                }

                foreach (var recipe in PlaceableInteractionDesc.Enumerator)
                {
                    if (recipe.IsVisibleInCompendium() && MatchesInteraction(recipe))
                    {
                        methods.Add(CreateInteraction(recipe));
                    }
                }

                return methods.Count > 0 ? VStack.Create(children: methods) : Element.Null;
            }

            private static bool HasOutcome(IEnumerable<PlaceableGrowthOutcomeV2> outcomes, int placeableId) =>
                outcomes != null && outcomes.Any(outcome => outcome.Probability > 0 && outcome.PlaceableId == placeableId);

            private bool MatchesPlacement(PlaceablePlacementDesc recipe) => Props.entityType == EntityType.Placeable
                ? Props.obtaining && recipe.PlacedPlaceableId == Props.entityId
                : !Props.obtaining && recipe.InputItem.ContainsEntity(Props.entityType, Props.entityId);

            private bool MatchesGrowth(PlaceableGrowthDesc recipe) => Props.obtaining
                ? HasOutcome(recipe.OutcomesV2, Props.entityId)
                : recipe.PlaceableId == Props.entityId && recipe.OutcomesV2?.Any(outcome => outcome.PlaceableId > 0 && outcome.Probability > 0) == true;

            private bool MatchesExtraction(ExtractionRecipeDesc recipe) => Props.obtaining && recipe.ResourceId != 0 &&
                recipe.SpawnedPlaceables?.Any(spawn => spawn.PlaceableId == Props.entityId && spawn.Chance > 0) == true;

            private bool MatchesInteraction(PlaceableInteractionDesc recipe)
            {
                if (Props.entityType == EntityType.Placeable)
                {
                    return Props.obtaining
                        ? HasOutcome(recipe.OnDestroyOutcomes, Props.entityId)
                        : recipe.PlaceableId == Props.entityId;
                }

                return Props.obtaining
                    ? recipe.OutputItemStacks.Any(stack => stack.ContainsEntity(Props.entityType, Props.entityId)) ||
                      recipe.OnDestroyYield?.Any(stack => stack.ContainsEntity(Props.entityType, Props.entityId)) == true
                    : recipe.ConsumedItemStacks.Any(stack => stack.ItemId == Props.entityId && Props.entityType.IsEqualTo(stack.ItemType));
            }

            [RequiresManagedContext]
            private Element CreatePlacement(PlaceablePlacementDesc recipe)
            {
                var requirements = CreateRequirements(recipe.LevelRequirements, recipe.ToolRequirements);
                if (recipe.RequiredBiomes.Count > 0)
                {
                    requirements.Add(H6.Create(className: "text-center", text: "Biomes"));
                    var biomes = new Children();
                    foreach (var biome in recipe.RequiredBiomes)
                    {
                        biomes.Add(EntityConcept.Create(type: EntityType.Biome, id: (int)biome, clickAction: OnEntityNavigation));
                    }
                    requirements.Add(Grid.Create(gap: 1, children: biomes));
                }
                if (recipe.Buildings.Count > 0)
                {
                    requirements.Add(H6.Create(className: "text-center", text: "Nearby buildings"));
                    var buildings = new Children();
                    foreach (var buildingId in recipe.Buildings)
                    {
                        buildings.Add(EntityConcept.Create(type: EntityType.Building, id: buildingId, clickAction: OnEntityNavigation));
                    }
                    requirements.Add(Grid.Create(gap: 1, children: buildings));
                }

                return EntityDetailPanel.Create(title: "Place", children: new Children
                {
                    requirements.Count > 0 ? CreateRecipeSection("Requirements", requirements, stretchContent: true) : Element.Null,
                    CreateRecipeSection("Materials required", new Children { CreateItem(recipe.InputItem) }),
                    CreateRecipeArrow(),
                    CreateRecipeSection("Outputs", new Children { CreatePlaceable(recipe.PlacedPlaceableId) })
                });
            }

            [RequiresManagedContext]
            private Element CreateGrowth(PlaceableGrowthDesc recipe)
            {
                var duration = recipe.Time.Count > 1
                    ? $"{TimeFormat.Short(recipe.Time[0])} - {TimeFormat.Short(recipe.Time[1])}"
                    : recipe.Time.Count == 1 ? TimeFormat.Short(recipe.Time[0]) : string.Empty;
                return EntityDetailPanel.Create(title: "Grow", children: new Children
                {
                    !string.IsNullOrEmpty(duration)
                        ? CreateRecipeSection("Requirements", new Children { P.Create(text: $"Time: {duration}") })
                        : Element.Null,
                    CreateRecipeSection("Inputs", new Children { CreatePlaceable(recipe.PlaceableId) }),
                    CreateRecipeArrow(),
                    CreateRecipeSection("Outputs", new Children { Grid.Create(gap: 1, children: CreateOutcomes(recipe.OutcomesV2)) })
                });
            }

            [RequiresManagedContext]
            private Element CreateInteraction(PlaceableInteractionDesc recipe)
            {
                var inputs = new Children { CreatePlaceable(recipe.PlaceableId) };
                foreach (var stack in recipe.ConsumedItemStacks)
                {
                    inputs.Add(EntityInstance.Create(
                        type: stack.ItemType == ItemType.Item ? EntityType.Item : EntityType.Cargo,
                        id: stack.ItemId,
                        quantity: stack.Quantity,
                        selectable: true,
                        clickAction: OnEntityNavigation));
                }

                var outputs = new Children();
                foreach (var stack in recipe.OutputItemStacks) outputs.Add(CreateItem(stack));
                if (recipe.OnDestroyYield != null)
                {
                    foreach (var stack in recipe.OnDestroyYield) outputs.Add(CreateItem(stack));
                }
                foreach (var outcome in CreateOutcomes(recipe.OnDestroyOutcomes)) outputs.Add(outcome);
                var requirements = CreateRequirements(recipe.LevelRequirements, recipe.ToolRequirements);

                return EntityDetailPanel.Create(
                    title: string.IsNullOrWhiteSpace(recipe.VerbPhrase) ? "Interact" : recipe.VerbPhrase,
                    children: new Children
                    {
                        requirements.Count > 0 ? CreateRecipeSection("Requirements", requirements, stretchContent: true) : Element.Null,
                        CreateRecipeSection("Inputs", new Children { Grid.Create(gap: 1, children: inputs) }),
                        outputs.Count > 0 ? CreateRecipeArrow() : Element.Null,
                        outputs.Count > 0
                            ? CreateRecipeSection("Outputs", new Children { Grid.Create(gap: 1, children: outputs) })
                            : Element.Null
                    });
            }

            [RequiresManagedContext]
            private Children CreateRequirements(IEnumerable<LevelRequirement> levels, IEnumerable<BitCraft.Spacetime.ToolRequirement> tools)
            {
                var requirements = new Children();
                foreach (var level in levels) requirements.Add(SkillRequirement.Create(id: level.SkillId, level: level.Level));
                foreach (var tool in tools) requirements.Add(ToolRequirement.Create(id: tool.ToolType, tier: tool.Level));
                return requirements;
            }

            [RequiresManagedContext]
            private Children CreateOutcomes(IEnumerable<PlaceableGrowthOutcomeV2> outcomes)
            {
                var children = new Children();
                if (outcomes == null) return children;
                foreach (var outcome in outcomes)
                {
                    if (outcome.PlaceableId <= 0 || outcome.Probability <= 0) continue;
                    children.Add(CreatePlaceable(outcome.PlaceableId));
                }
                return children;
            }

            [RequiresManagedContext]
            private Element CreateItem(ItemStack stack) => EntityInstance.Create(
                type: stack.ItemType == ItemType.Item ? EntityType.Item : EntityType.Cargo,
                id: stack.ItemId,
                quantity: stack.Quantity,
                selectable: true,
                clickAction: OnEntityNavigation);

            [RequiresManagedContext]
            private Element CreatePlaceable(int id) => EntityConcept.Create(type: EntityType.Placeable, id: id, clickAction: OnEntityNavigation);

            private void OnEntityNavigation(EntityType type, int id) => Props.entityNavigationAction?.Invoke(type, id);
        }

        [RishValueType]
        public struct PlaceableMethodsProps
        {
            public EntityType entityType;
            public int entityId;
            public bool obtaining;
            [IgnoreComparison]
            public Action<EntityType, int> entityNavigationAction;
        }
    }
}