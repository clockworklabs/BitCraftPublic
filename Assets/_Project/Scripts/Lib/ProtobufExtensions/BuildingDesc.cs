using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using BitCraft.Internationalization;
using BitCraft.UI.Randy;
using UnityEngine;

namespace BitCraft.Spacetime
{

    public partial class BuildingDesc
    {
        public static IEnumerable<BuildingDesc> Enumerator => SpacetimeService.conn.Db.BuildingDesc.Iter();

        public int PrimaryKey => Id;

        public static BuildingDesc Get(int id) => SpacetimeService.conn.Db.BuildingDesc.Id.Find(id);
        public static bool TryGet(int id, out BuildingDesc result)
        {
            result = Get(id);
            return result != null;
        }
        // Note: Only used in cheats and linking via chat. If this becomes part of a hot loop, we might want to index it on the server to get a matching index on client.
        public static BuildingDesc GetByName(string name, Language language = null) => Enumerator.FirstOrDefault(x => string.Equals(I18N.Get(x.Name, language), name, StringComparison.OrdinalIgnoreCase));
        public static bool TryGetByName(string name, out BuildingDesc result) => TryGetByName(name, null, out result);
        public static bool TryGetByName(string name, Language language, out BuildingDesc result)
        {
            result = GetByName(name, language);
            return result != null;
        }

        public bool FulfillsFunction(int type, int level)
        {
            return Functions.Any(f => f.FunctionType == type && f.Level >= level);
        }

        public bool FulfillsFunction(BuildingCategory category, int level)
        {
            return Functions.Any(f => BuildingTypeDesc.Get(f.FunctionType).Category == category && f.Level >= level);
        }

        public bool HasCategory(BuildingCategory category)
        {
            return Categories.Contains(category);
        }
        public bool HasAnyOfTheCategories(params BuildingCategory[] categories) => categories.Any(category => Categories.Contains(category));

        public bool HasFunctionType(int functionType, out BuildingFunction result)
        {
            foreach (var function in Functions)
            {
                if (functionType == function.FunctionType)
                {
                    result = function;
                    return true;
                }
            }

            result = default;
            return false;
        }

        public bool HasFunctionType(int functionType) => HasFunctionType(functionType, out var _);

        public bool IsPassiveCraftBuilding()
        {
            if (!HasCategory(BuildingCategory.Crafting))
            {
                return false;
            }

            foreach (var function in Functions)
            {
                if (function.HasInventory())
                {
                    return true;
                }
            }

            return false;
        }

        public bool IsStorageBuilding()
        {
            return HasCategory(BuildingCategory.Storage) ||
                HasCategory(BuildingCategory.TradingPost) ||
                HasCategory(BuildingCategory.Barter) ||
                HasCategory(BuildingCategory.RentTerminal) ||
                HasCategory(BuildingCategory.Bank) ||
                HasCategory(BuildingCategory.RegionalBank);
        }

        public bool RelatesToSkill(int skillId) => skillId switch
        {
            1 => true, // Any
            2 => HasFunctionType(44), // Forestry => Forester's Station
            3 => HasFunctionType(20), // Carpentry => Carpentry Station
            4 => HasFunctionType(22) || HasFunctionType(21), // Masonry => Masonry Station or Kiln
            5 => HasFunctionType(635094930), // Mining => Mining Station
            6 => HasFunctionType(25) || HasFunctionType(24), // Smithing => Smithing Station or Smelter
            7 => HasFunctionType(48), // Scholar => Scholar's Station
            8 => HasFunctionType(16) || HasFunctionType(15), // Leatherworking => Leatherworking Station or Tanning
            9 => HasFunctionType(1559722792), // Hunting => Hunting Station
            10 => HasFunctionType(17) || HasFunctionType(14), // Tailoring => Tailoring Station or Loom
            11 => HasFunctionType(33) || HasFunctionType(34), // Farming => Farmer's Station or Farm Field
            12 => HasFunctionType(40), // Fishing => Fisher's Station
            13 => HasFunctionType(13) || HasFunctionType(12) || HasFunctionType(41), // Cooking => Cooking Station or Oven or Fire or Meat Smoker
            14 => HasFunctionType(2012420824), // Foraging => ForagingStation
            _ => false
        };

        public int ItemStorageIndex()
        {
            int curIndex = -1;
            foreach (var function in Functions)
            {
                if (function.CargoSlots > 0 || function.RefiningSlots > 0 || function.StorageSlots > 0)
                {
                    curIndex++;
                    if (function.StorageSlots > 0)
                    {
                        return curIndex;
                    }
                }
            }
            return -1;
        }

        public int CargoStorageIndex()
        {
            int curIndex = -1;
            foreach (var function in Functions)
            {
                if (function.CargoSlots > 0 || function.RefiningSlots > 0 || function.StorageSlots > 0)
                {
                    curIndex++;
                    if (function.CargoSlots > 0)
                    {
                        return curIndex;
                    }
                }
            }
            return -1;
        }


        private List<BuildingCategory> _categories;
        public List<BuildingCategory> Categories
        {
            get
            {
                if (_categories == null)
                {
                    _categories = new List<BuildingCategory>();
                    foreach (var f in Functions)
                    {
                        if (!_categories.Contains(BuildingTypeDesc.Get(f.FunctionType).Category))
                        {
                            _categories.Add(BuildingTypeDesc.Get(f.FunctionType).Category);
                        }
                    }
                }
                return _categories;
            }
        }

        private List<string> _actions;
        public List<string> Actions
        {
            get
            {
                if (_actions == null)
                {
                    _actions = new List<string>();
                    foreach (var f in Functions)
                    {
                        foreach (var action in BuildingTypeDesc.Get(f.FunctionType).Actions)
                        {
                            if (!_actions.Contains(action))
                            {
                                _actions.Add(action);
                            }
                        }
                    }
                }
                return _actions;
            }
        }

        public bool HoldsCargo
        {
            get
            {
                // A.G.: Note: this returns true if ANY function holds cargo storage. While it's handled correctly on server, it will be a problem on client if we have
                // a building with both storage and cargo functions.
                foreach (var f in Functions)
                {
                    if (f.CargoSlots > 0)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        public int Level
        {
            get
            {
                var maxLevel = -1;
                foreach (var f in Functions)
                {
                    if (f.Level > maxLevel)
                    {
                        maxLevel = f.Level;
                    }
                }
                return maxLevel;
            }
        }

        public static List<BuildingDesc> GetBuildings(BuildingRequirement buildingRequirement)
        {
            List<BuildingDesc> buildings = null;
            foreach (var building in SpacetimeService.conn.Db.BuildingDesc.Iter())
            {
                if (building.FulfillsFunction(buildingRequirement.BuildingType, buildingRequirement.Tier))
                {
                    if (buildings == null)
                    {
                        buildings = new List<BuildingDesc>();
                    }
                    buildings.Add(building);
                }
            }
            return buildings;
        }

        public static string GetDetails(int id, int count = 0) => GetDetails(Get(id), count);
        public static string GetDetails(BuildingDesc building, int count = 0)
        {
            if (building == null)
            {
                return null;
            }

            string str = $"<style=h4><b>{{0}}</b></style>\n<style=h4>Max Health: {{1}}</style>\n|~{building.Name}|~{building.MaxHealth}";

            bool displayedCraftTitle = false;

            foreach (var f in building.Functions)
            {
                if (f.StorageSlots > 0)
                {
                    str = $"{{0}}<style=h4yellow><b>\n[Storage]</b></style>\n<style=h4>{{1}} Slots</style>\n|~{str}|~{f.StorageSlots}";
                }
                if (f.CargoSlots > 0)
                {
                    str = $"{{0}}<style=h4yellow><b>\n[Cargo]</b></style>\n<style=h4>{{1}} Slots</style>\n|~{str}|~{f.CargoSlots}";
                }
                var functionType = BuildingTypeDesc.Get(f.FunctionType);
                if (functionType.Category == BuildingCategory.Crafting)
                {
                    if (!displayedCraftTitle)
                    {
                        displayedCraftTitle = true;
                        str = $"{{0}}<style=h4yellow><b>\n[Crafting]</b></style>\n|~{str}";
                    }
                    str = $"{{0}}<style=h4>{{1}} Lvl: {{2}} {{3}}</style>\n|~{str}|~{functionType.Name}|~{f.Level}|~{(f.CraftingSlots > 0 ? $" - {{0}} Crafting Slots|~{f.CraftingSlots}" : "")}";
                }
            }
            if (building.RestedBuffDuration > 0)
            {
                str = $"{{0}}<style=h4yellow><b>\n[Bed]</b></style>\n<style=h4>Rested: {{1}}</style>\n|~{str}|~{TimeFormat.Long(building.RestedBuffDuration)}";
            }
            if (building.LightRadius > 0)
            {
                str = $"{{0}}<style=h4yellow><b>\n[Light]</b></style>\n<style=h4>Radius: {{1}}</style>\n|~{str}|~{building.LightRadius}";
            }

            return str;
        }

        private List<CraftingRecipeDesc> _craftingRecipes;
        public List<CraftingRecipeDesc> GetCraftingRecipes()
        {
            if (_craftingRecipes == null)
            {
                _craftingRecipes = new List<CraftingRecipeDesc>();
                foreach (var recipe in CraftingRecipeDesc.Enumerator)
                {
                    if (recipe.BuildingRequirement != null)
                    {
                        if (FulfillsFunction(recipe.BuildingRequirement.BuildingType, recipe.BuildingRequirement.Tier))
                        {
                            _craftingRecipes.Add(recipe);
                        }
                    }
                }
            }

            return _craftingRecipes;
        }

        public int CraftingSlots()
        {
            foreach (var function in Functions)
            {
                if (function.CraftingSlots > 0)
                {
                    return function.CraftingSlots;
                }
            }
            return 0;
        }

        public int RefiningSlots()
        {
            foreach (var function in Functions)
            {
                var slots = Mathf.Max(function.RefiningSlots, function.RefiningCargoSlots);
                if (slots > 0)
                {
                    return slots;
                }
            }
            return 0;
        }

        public int ConcurrentSlots()
        {
            foreach (var function in Functions)
            {
                if (function.CraftingSlots > 0)
                {
                    return function.ConcurrentCraftsPerPlayer;
                }
                if (function.RefiningSlots > 0)
                {
                    return function.ConcurrentCraftsPerPlayer;
                }
            }
            return 0;
        }


    }

}