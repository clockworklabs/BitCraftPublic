using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using BitCraft;
using BitCraft.Internationalization;

namespace BitCraft.Spacetime
{
    public partial class CargoDesc
    {
        public static IEnumerable<CargoDesc> Enumerator => SpacetimeService.conn.Db.CargoDesc.Iter();

        public int PrimaryKey => Id;

        public static CargoDesc Get(int id) => SpacetimeService.conn.Db.CargoDesc.Id.Find(id);
        public static bool TryGet(int id, out CargoDesc result)
        {
            result = Get(id);
            return result != null;
        }
        // Note: Only used in cheats and linking via chat. If this becomes part of a hot loop, we might want to index it on the server to get a matching index on client.
        public static CargoDesc GetByName(string name, Language language = null) => Enumerator.FirstOrDefault(x => string.Equals(I18N.Get(x.Name, language), name, StringComparison.OrdinalIgnoreCase));
        public static bool TryGetByName(string name, out CargoDesc result) => TryGetByName(name, null, out result);
        public static bool TryGetByName(string name, Language language, out CargoDesc result)
        {
            result = GetByName(name, language);
            return result != null;
        }

        public static string GetDetails(int id) => GetDetails(Get(id));
        public static string GetDetails(CargoDesc cargo)
        {
            if (cargo == null)
            {
                return null;
            }

            bool acquired = Discovery.AcquiredCargo(cargo.Id);
            bool discovered = Discovery.DiscoveredCargo(cargo.Id);
            string editorInfo = null;
#if UNITY_EDITOR
            editorInfo = $" [{cargo.Id}]";
#endif
            string str = $"<style=p><style=h4><b>{cargo.Name}</b></style>\n";

            //Discovery State
            if (acquired)
            {
                str = $"{str}<style=green>[ACQUIRED]</style>\n";
            }
            else if (discovered)
            {
                str = $"{str}<style=yellow>[DISCOVERED]</style>\n";
            }
            else
            {
                str = $"{str}<style=redbig>[UNKNOWN]</style>\n";
            }
            str = $"{str}<style=h4yellow>[Cargo]</style>\n\n{cargo.Description}\n";

            return str;
        }

        public bool CanBeCrafted() => CraftingRecipeDesc.Enumerator.Any(recipe => Discovery.DiscoveredCrafting(recipe.Id) && recipe.CraftedCargoId == Id);
        public bool CanBeUsedToCraft() => CraftingRecipeDesc.Enumerator.Any(recipe => Discovery.DiscoveredCrafting(recipe.Id) && recipe.InputCargoId == Id);
    }
}