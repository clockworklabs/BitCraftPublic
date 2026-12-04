using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class ExtractionRecipeDesc
    {
        private static Dictionary<int, List<ExtractionRecipeDesc>> OutputIndex;

        public static IEnumerable<ExtractionRecipeDesc> Enumerator => SpacetimeService.conn.Db.ExtractionRecipeDesc.Iter();

        public int PrimaryKey => Id;
        public int ResourceKey => ResourceId;
        public int CargoKey => CargoId;
        public int OutputKey => ExtractedItemStacks[0].ItemStack.ItemId;

        public bool IsCargoExtract()
        {
            return CargoId != 0;
        }

        public bool IsResourceExtract()
        {
            return ResourceId != 0;
        }

        public static void Init()
        {
            OutputIndex = new Dictionary<int, List<ExtractionRecipeDesc>>();
            foreach (var recipe in Enumerator)
            {
                if (recipe.ExtractedItemStacks.Count > 0)
                {
                    if (!OutputIndex.ContainsKey(recipe.OutputKey))
                    {
                        OutputIndex[recipe.OutputKey] = new List<ExtractionRecipeDesc>();
                    }
                    OutputIndex[recipe.OutputKey].Add(recipe);
                }
            }
        }

        public static List<ExtractionRecipeDesc> GetRecipeFromOutputItem(int id)
        {
            List<ExtractionRecipeDesc> recipe = null;
            OutputIndex.TryGetValue(id, out recipe);
            return recipe;
        }

        public static ExtractionRecipeDesc GetRecipeFromResource(int resourceId)
        {
            return SpacetimeService.conn.Db.ExtractionRecipeDesc.ResourceId.Filter(resourceId).FirstOrDefault();
        }

        public static bool TryGetFromResource(int resourceId, out ExtractionRecipeDesc value)
        {
            value = GetRecipeFromResource(resourceId);
            return value != null;
        }

        public static ExtractionRecipeDesc GetRecipeFromCargo(int cargoId)
        {
            return Enumerator.Where(er => er.CargoId == cargoId).FirstOrDefault();
        }

        public static bool TryGetFromCargo(int cargoId, out ExtractionRecipeDesc value)
        {
            value = GetRecipeFromCargo(cargoId);
            return value != null;
        }

        public static ExtractionRecipeDesc Get(int id) => SpacetimeService.conn.Db.ExtractionRecipeDesc.Id.Find(id);
        public static bool TryGet(int id, out ExtractionRecipeDesc value)
        {
            value = Get(id);
            return value != null;
        }

        public bool CanGetItem(ItemDesc item) => CanGetItem(item.Id);

        public bool CanGetItem(int itemId)
        {
            if (ExtractedItemStacks != null && ExtractedItemStacks.Any(stack => stack?.ItemStack.ItemId == itemId))
            {
                return true;
            }

            var resource = ResourceDesc.Get(ResourceKey);
            if (resource?.OnDestroyYield != null && resource.OnDestroyYield.Any(stack => stack?.ItemId == itemId))
            {
                return true;
            }

            return false;
        }

        public bool CanGetCargo(CargoDesc cargo) => CanGetCargo(cargo.Id);

        public bool CanGetCargo(int cargoId)
        {
            var cargo = CargoDesc.Get(CargoId);
            if (cargo?.OnDestroyYieldCargos != null && cargo.OnDestroyYieldCargos.Any(id => id == cargoId))
            {
                return true;
            }

            var resource = ResourceDesc.Get(ResourceKey);
            if (resource?.OnDestroyYield != null && resource.OnDestroyYield.Any(cargo => cargo.ItemType == ItemType.Cargo && cargo.ItemId == cargoId))
            {
                return true;
            }

            return false;
        }

        public SkillType? GetSkillType()
        {
            if (ExperiencePerProgress.Count > 0)
            {
                var skillId = ExperiencePerProgress[0].SkillId;
                if (skillId > (int)SkillType.Any)
                {
                    return (SkillType)skillId;
                }
            }
            return null;
        }
    }
}