using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class CraftingRecipeDesc
    {
        public static IEnumerable<CraftingRecipeDesc> Enumerator => SpacetimeService.conn.Db.CraftingRecipeDesc.Iter();

        public int PrimaryKey => Id;

        public ItemStack CraftedItemStack => CraftedItemStacks != null && CraftedItemStacks.Count > 0 ? CraftedItemStacks[0] : null;

        public int CraftedItemId => CraftedItemStack.ItemType == ItemType.Item ? CraftedItemStack.ItemId : 0;
        public int CraftedItemQuantity => CraftedItemStack?.Quantity ?? 0;
        public ItemDesc CraftedItem => ItemDesc.Get(CraftedItemId);

        public int CraftedCargoId => CraftedItemStack.ItemType == ItemType.Cargo ? CraftedItemStack.ItemId : 0;
        public CargoDesc CraftedCargo => CargoDesc.Get(CraftedCargoId);

        public static CraftingRecipeDesc Get(int id) => SpacetimeService.conn.Db.CraftingRecipeDesc.Id.Find(id);
        public static bool TryGet(int id, out CraftingRecipeDesc recipe)
        {
            recipe = Get(id);
            return recipe != null;
        }

        /*
        public static CraftingRecipeDesc Get(int outputItemId, int buildingTypeId)
        {
            var foundRecipes = Query(c => c.CraftedItemStacks[0].ItemId == outputItemId
                        && c.BuildingRequirement.BuildingType == buildingTypeId);
            return foundRecipes.FirstOrDefault();
        }
        */
        // private Building _building;
        // public Building Building
        // {
        //     get
        //     {
        //         if (BuildingRequirement == null)
        //         {
        //             return null;
        //         }

        //         if (_building == null)
        //         {
        //             var minLevel = int.MaxValue;
        //             foreach (var b in Building.Enumerator)
        //             {
        //                 foreach (var f in b.Functions)
        //                 {
        //                     if (f.Type == BuildingRequirement.Type && f.Level >= BuildingRequirement.Tier && f.Level < minLevel)
        //                     {
        //                         minLevel = f.Level;
        //                         _building = b;
        //                     }
        //                 }
        //             }
        //         }

        //         // The lowest level building that satisfies the building requirements
        //         return _building;
        //     }
        // }

        public string GetNamePhrase()
        {
            var output1 = $"<style=yellow>{{0}}</style>|~{(CraftedItemStacks.Count >= 1 ? CraftedItemStacks[0].Name : null)}";
            var input1 = ConsumedItemStacks.Count >= 1 ? $"<style=yellow>{{0}}</style>|~{ConsumedItemStacks[0].Name}" : null;
            var input2 = ConsumedItemStacks.Count >= 2 ? $"<style=yellow>{{0}}</style>|~{ConsumedItemStacks[1].Name}" : null;
            var input3 = ConsumedItemStacks.Count >= 3 ? $"<style=yellow>{{0}}</style>|~{ConsumedItemStacks[2].Name}" : null;
            var input4 = ConsumedItemStacks.Count >= 4 ? $"<style=yellow>{{0}}</style>|~{ConsumedItemStacks[3].Name}" : null;
            var input5 = ConsumedItemStacks.Count >= 5 ? $"<style=yellow>{{0}}</style>|~{ConsumedItemStacks[4].Name}" : null;
            var input6 = ConsumedItemStacks.Count >= 6 ? $"<style=yellow>{{0}}</style>|~{ConsumedItemStacks[5].Name}" : null;
            return string.Format(Name, output1, input1, input2, input3, input4, input5, input6);
        }

        public string GetShortNamePhrase()
        {
            var output1 = CraftedItemStacks.Count >= 1 ? CraftedItemStacks[0].Name : null;
            var input1 = ConsumedItemStacks.Count >= 1 ? ConsumedItemStacks[0].Name : null;
            var input2 = ConsumedItemStacks.Count >= 2 ? ConsumedItemStacks[1].Name : null;
            var input3 = ConsumedItemStacks.Count >= 3 ? ConsumedItemStacks[2].Name : null;
            var input4 = ConsumedItemStacks.Count >= 4 ? ConsumedItemStacks[3].Name : null;
            var input5 = ConsumedItemStacks.Count >= 5 ? ConsumedItemStacks[4].Name : null;
            var input6 = ConsumedItemStacks.Count >= 6 ? ConsumedItemStacks[5].Name : null;
            return string.Format(Name, output1, input1, input2, input3, input4, input5, input6);
        }

        public int InputCargoId
        {
            get
            {
                return ConsumedItemStacks.Find(stack => stack.ItemType == ItemType.Cargo)?.ItemId ?? 0;
            }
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