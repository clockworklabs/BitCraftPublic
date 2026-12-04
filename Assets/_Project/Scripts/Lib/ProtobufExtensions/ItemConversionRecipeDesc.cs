using System.Collections.Generic;


namespace BitCraft.Spacetime
{
    public partial class ItemConversionRecipeDesc
    {
        public static IEnumerable<ItemConversionRecipeDesc> Enumerator => SpacetimeService.conn.Db.ItemConversionRecipeDesc.Iter();
        
        public static ItemConversionRecipeDesc Get(int id) => SpacetimeService.conn.Db.ItemConversionRecipeDesc.Id.Find(id);
        public static bool TryGet(int id, out ItemConversionRecipeDesc item)
        {
            item = Get(id);

            return item != null;
        }
        
        /// <summary>
        /// Get all the recipes with the passed ingredient
        /// </summary>
        /// <param name="ingredientId"> Id of the Ingredient that will be looked up</param>
        /// <returns>List of recipes that contain the passed ingredient</returns>
        public static List<ItemConversionRecipeDesc> GetRecipes(uint ingredientId, bool isCargo)
        {
            List<ItemConversionRecipeDesc> recipes = new List<ItemConversionRecipeDesc>();
            var itemType = isCargo ? ItemType.Cargo : ItemType.Item;
            foreach(var recipe in Enumerator)
            {
                foreach(var ingredient in recipe.InputItems)
                {
                    if(ingredient.ItemId == ingredientId && ingredient.ItemType == itemType)
                    {
                        recipes.Add(recipe);
                    }
                }
            }
            return recipes;
        }

        /// <summary>
        /// Returns the location context for a given tile
        /// </summary>
        /// <param name="largeHexTile"></param>
        /// <returns></returns>
        public static ItemConversionLocationContext GetLocationContext(LargeHexTile largeHexTile)
        {
            if (TerrainChunks.IsCellSubmerged(largeHexTile))
            {
                return ItemConversionLocationContext.Water;
            }
            else
            {
                return ItemConversionLocationContext.None;
            }
        }
    }
}