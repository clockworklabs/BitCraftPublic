using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class ResourcePlacementRecipeDesc
    {
        private static Dictionary<int, List<ResourcePlacementRecipeDesc>> ResourceIndex;
        private HashSet<int> SkillIds { get; } = new HashSet<int>();

        public static IEnumerable<ResourcePlacementRecipeDesc> Enumerator => SpacetimeService.conn.Db.ResourcePlacementRecipeDesc.Iter();

        public int PrimaryKey => Id;
        public int ResourceKey => ResourceDescriptionId;

        public ResourceDesc Resource => ResourceDesc.Get(ResourceDescriptionId);

        public static void Init()
        {
            ResourceIndex = new Dictionary<int, List<ResourcePlacementRecipeDesc>>();
            foreach (var recipe in Enumerator)
            {
                if (!ResourceIndex.TryGetValue(recipe.ResourceKey, out var recipesList))
                {
                    recipesList = new List<ResourcePlacementRecipeDesc>();
                    ResourceIndex[recipe.ResourceKey] = recipesList;
                }

                recipesList.Add(recipe);
            }

            /*
            // TODO: inferring building "Skill" category from the crafting recipes that a player
            // can do at that building. This should be coming from static data.
            var craftingBuildTypes = new Dictionary<int, List<CraftingRecipe>>();
            foreach (var crafting in CraftingRecipe.Enumerator)
            {
                if (crafting.BuildingRequirement != null)
                {
                    var type = crafting.BuildingRequirement.Type;
                    if (craftingBuildTypes.ContainsKey(type))
                    {
                        craftingBuildTypes[type].Add(crafting);
                    }
                    else
                    {
                        craftingBuildTypes[type] = new List<CraftingRecipe> { crafting };
                    }
                }
            }

            foreach (var ResourcePlacement in SpacetimeService.conn.Db.ResourcePlacementRecipeDesc.Iter())
            {
                foreach (var function in ResourcePlacement.Building.Functions)
                {
                    if (craftingBuildTypes.ContainsKey(function.FunctionType))
                    {
                        foreach (var crafting in craftingBuildTypes[function.FunctionType])
                        {
                            if (crafting.BuildingRequirement.Tier <= function.Level)
                            {
                                foreach (var skill in crafting.CompletionExperience)
                                {
                                    ResourcePlacement.SkillIds.Add(skill.SkillId);
                                }
                            }
                        }
                    }
                }
            }
            */
        }

        public static ResourcePlacementRecipeDesc Get(int id) => SpacetimeService.conn.Db.ResourcePlacementRecipeDesc.Id.Find(id);
        public static bool TryGet(int id, out ResourcePlacementRecipeDesc value)
        {
            value = Get(id);
            return value != null;
        }

        public static ResourcePlacementRecipeDesc GetByResourceId(int id)
        {
            ResourceIndex.TryGetValue(id, out var recipe);

            return recipe?.First();
        }

        public static bool TryGetByResourceId(int id, out ResourcePlacementRecipeDesc desc)
        {
            desc = GetByResourceId(id);
            return desc != null;
        }

        public bool IsForSkill(int skillId)
        {
            return SkillIds.Contains(skillId);
        }
    }
}