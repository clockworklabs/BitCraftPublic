using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class ConstructionRecipeDesc
    {
        private static Dictionary<int, List<ConstructionRecipeDesc>> BuildingIndex;
        private HashSet<int> SkillIds { get; } = new HashSet<int>();

        public static IEnumerable<ConstructionRecipeDesc> Enumerator => SpacetimeService.conn.Db.ConstructionRecipeDesc.Iter();

        public int PrimaryKey => Id;
        public int BuildingKey => BuildingDescriptionId;

        public BuildingDesc Building => BuildingDesc.Get(BuildingDescriptionId);

        public static void Init()
        {
            BuildingIndex = new Dictionary<int, List<ConstructionRecipeDesc>>();
            foreach (var recipe in Enumerator)
            {
                if (!BuildingIndex.TryGetValue(recipe.BuildingKey, out var recipesList))
                {
                    recipesList = new List<ConstructionRecipeDesc>();
                    BuildingIndex[recipe.BuildingKey] = recipesList;
                }

                recipesList.Add(recipe);
            }


            // TODO: inferring building "Skill" category from the crafting recipes that a player
            // can do at that building. This should be coming from static data.
            var craftingBuildTypes = new Dictionary<int, List<CraftingRecipeDesc>>();
            foreach (var crafting in CraftingRecipeDesc.Enumerator)
            {
                if (crafting.BuildingRequirement != null)
                {
                    var type = crafting.BuildingRequirement.BuildingType;
                    if (craftingBuildTypes.ContainsKey(type))
                    {
                        craftingBuildTypes[type].Add(crafting);
                    }
                    else
                    {
                        craftingBuildTypes[type] = new List<CraftingRecipeDesc> { crafting };
                    }
                }
            }

            foreach (var construction in Enumerator)
            {
                foreach (var function in construction.Building.Functions)
                {
                    if (craftingBuildTypes.ContainsKey(function.FunctionType))
                    {
                        foreach (var crafting in craftingBuildTypes[function.FunctionType])
                        {
                            if (crafting.BuildingRequirement.Tier <= function.Level)
                            {
                                foreach (var skill in crafting.ExperiencePerProgress)
                                {
                                    construction.SkillIds.Add(skill.SkillId);
                                }
                            }
                        }
                    }
                }
            }
        }

        public static ConstructionRecipeDesc Get(int id) => SpacetimeService.conn.Db.ConstructionRecipeDesc.Id.Find(id);
        public static bool TryGet(int id, out ConstructionRecipeDesc desc)
        {
            desc = Get(id);
            return desc != null;
        }

        public static ConstructionRecipeDesc GetByBuildingId(int id)
        {
            BuildingIndex.TryGetValue(id, out var recipe);

            return recipe?.First();
        }

        public static bool TryGetByBuildingId(int id, out ConstructionRecipeDesc desc)
        {
            desc = GetByBuildingId(id);
            return desc != null;
        }

        public bool IsForSkill(int skillId)
        {
            return SkillIds.Contains(skillId);
        }
    }
}