#if ODIN_INSPECTOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Object = UnityEngine.Object;

namespace BitCraft.StaticData
{
    public class ToolFunnelUp : BatchAction
    {
        private struct ItemMapKey : IEquatable<ItemMapKey>
        {
            public int Tier;
            public Rarity Rarity;

            public override string ToString()
            {
                return $"Tier {Tier} {Rarity}";
            }

            public bool Equals(ItemMapKey other)
            {
                return Tier == other.Tier && Rarity == other.Rarity;
            }

            public override bool Equals(object obj)
            {
                return obj is ItemMapKey other && Equals(other);
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(Tier, (int)Rarity);
            }
        }

        protected override string Description => "Creates the static data entries necessary for tiered tool content. " +
                                                 "Specifically, this creates the Item, Tool, Equipment, Crafting Recipe, " +
                                                 "and ItemList entries for however many tiers you want to generate. Note " +
                                                 "that this tool uses the flint data of a tool as a template, so if you want to " +
                                                 "modify a tool type, then modify the flint version of that tool.";

        [EnableGUI, ShowInInspector, PropertyOrder(-1), InlineEditor]
        public ToolFunnelUpSettings Settings => StaticDataHelper.LoadGlobal<ToolFunnelUpSettings>();

        private int _warningCount;

        private Dictionary<ItemMapKey, Item> _itemMap;
        private Dictionary<ItemMapKey, Item> _rerollMap; // Maps <tier, rarity> to the itemList for re-rolling. 

        protected override void Execute()
        {
            StaticDataCache.RefreshAll();

            _warningCount = 0;

            foreach (var toolType in Settings.toolsToGenerate)
            {
                Generate(toolType);
            }

            AssetDatabase.SaveAssets();

            if (_warningCount > 0)
            {
                ShowInfo(
                    $"Success, but with {_warningCount} warnings. See the Unity Console for details. Be sure to hit ctrl + S to save the corrected static data IDs. If you don't you'll have ID conflicts!");
            }
            else
            {
                ShowInfo(
                    "Success! Be sure to hit ctrl + S to save the corrected static data IDs. If you don't you'll have ID conflicts!");
            }
        }

        private void Generate(ToolType toolToGenerate)
        {
            _itemMap = new Dictionary<ItemMapKey, Item>();
            _rerollMap = new Dictionary<ItemMapKey, Item>();

            var flintTool = StaticDataCache<Tool>.Get()
                .FirstOrDefault(t => t.toolType == toolToGenerate && t.DisplayName.StartsWith("Flint"));
            if (flintTool == null)
            {
                ShowError(
                    $"Couldn't find a Tool of type {toolToGenerate.DisplayName} that starts with 'Flint'. Skipping this ToolType entirely.");
                return;
            }

            var flintItem = flintTool.item;
            var flintWeapon = StaticDataCache<Weapon>.Get().FirstOrDefault(w => w.item == flintItem);

            var flintEquipment = StaticDataCache<Equipment>.Get()
                .FirstOrDefault(eq => eq.item == flintItem);
            if (flintEquipment == null)
            {
                ShowError(
                    $"Couldn't find Equipment that is a {flintItem.DisplayName}. Skipping this ToolType entirely.");
                return;
            }

            for (int tier = Settings.generateUpToTier; tier >= 1; tier--)
            {
                foreach (var r in Enum.GetValues(typeof(Rarity)))
                {
                    var rarity = (Rarity)r;
                    if (rarity == Rarity.Default)
                    {
                        continue;
                    }
                    //skip impossible rarities

                    if ((int)rarity > tier)
                    {
                        continue;
                    }

                    var tierName = Settings.GetTierInfo(tier).name;

                    var item = GenerateItemAsset(tier, flintItem, toolToGenerate, rarity);
                    var tool = GenerateToolAsset(flintTool, item);
                    var equipment = GenerateEquipmentAsset(flintEquipment, item, tierName);

                    // No point in scrapping T1
                    if (tier > 1)
                    {
                        var scrapRecipe = GenerateScrapRecipe(item);
                    }

                    // Is it a weapon? (e.g. Bow)
                    if (flintWeapon != null)
                    {
                        GenerateWeaponAsset(flintWeapon, item);
                    }

                    // Can be upgraded (not last tier).
                    if (tier < Settings.generateUpToTier)
                    {
                        var itemList = GenerateItemListAsset(item);
                        var itemListItem = GenerateItemListItemAsset(itemList);
                        var craftingRecipe = GenerateCraftingRecipeAsset(item, itemListItem);
                        _rerollMap.Add(new ItemMapKey { Rarity = rarity, Tier = tier + 1 }, itemListItem);
                    }

                    _itemMap.Add(new ItemMapKey { Rarity = rarity, Tier = tier }, item);
                }
            }

            GenerateT1CraftingRecipe(_itemMap[new ItemMapKey { Tier = 1, Rarity = Rarity.Common }]);

            GenerateRerollRecipes();
        }

        private void GenerateRerollRecipes()
        {
            for (int tier = 1; tier <= Settings.generateUpToTier; tier++)
            {
                foreach (var r in Enum.GetValues(typeof(Rarity)))
                {
                    var rarity = (Rarity)r;

                    // Disallow upgrading to an impossible rarity-tier combo (i.e. T1 Common shouldn't be re-rollable)
                    if (rarity == Rarity.Default || (int)rarity >= tier || rarity == Rarity.Mythic)
                    {
                        continue;
                    }

                    var key = new ItemMapKey { Rarity = rarity, Tier = tier };
                    var item = _itemMap[key];
                    var rerollList = _rerollMap[key];
                    GenerateRerollRecipeAsset(item, rerollList);
                }
            }
        }

        private Item GenerateItemAsset(int tier, Item flintItem, ToolType toolType, Rarity rarity)
        {
            var tierName = Settings.GetTierInfo(tier).name;
            var itemName = $"{tierName} {toolType.DisplayName}";
            var item = StaticDataCache<Item>.Get().FirstOrDefault(it => it.itemName == itemName && it.rarity == rarity);
            var isNewAsset = item == null;

            if (isNewAsset)
            {
                if (!Settings.allowNewStaticData)
                {
                    ShowError("A new item of static data was created when you've disallowed this behaviour. If you're generating new content, then tick the allowNewStaticData box. If not, then something has gone wrong and we're aborting early.");
                    throw new Exception($"Error - duplicate {tier} - {rarity} - {flintItem.DisplayName}");
                }
                item = ScriptableObject.CreateInstance<Item>();
            }

            StaticDataHelper.CloneTemplate(flintItem, item);

            item.itemName = itemName;
            item.description = item.description.Replace("flint", tierName.ToLower());
            item.iconAssetName = item.iconAssetName.Replace("T1_Flint", $"{tierName}");
            // item.iconAssetName = $"GeneratedIcons/Other/GeneratedIcons/Items/Tools/{tierName}{toolType.DisplayName}{rarity}";
            item.tier = tier;
            item.rarity = rarity;
            item.editorDisplayName = $"{itemName} [{rarity}]";

            if (isNewAsset)
            {
                item.SaveToFile();
            }
            else
            {
                EditorUtility.SetDirty(item);
            }

            return item;
        }

        private Tool GenerateToolAsset(Tool flintTool, Item itemAsset)
        {
            var tool = StaticDataCache<Tool>.Get().FirstOrDefault(t => t.item == itemAsset);
            var isNewAsset = tool == null;

            if (isNewAsset)
            {
                if (!Settings.allowNewStaticData)
                {
                    ShowError("A new item of static data was created when you've disallowed this behaviour. If you're generating new content, then tick the allowNewStaticData box. If not, then something has gone wrong and we're aborting early.");
                    throw new Exception($"Error - duplicate {itemAsset.DisplayName}");
                }
                tool = ScriptableObject.CreateInstance<Tool>();
            }

            StaticDataHelper.CloneTemplate(flintTool, tool);

            tool.item = itemAsset;
            tool.tier = itemAsset.tier + 1;
            tool.power = Settings.GetToolPower(itemAsset.tier, itemAsset.rarity);

            if (isNewAsset)
            {
                tool.SaveToFile();
            }
            else
            {
                EditorUtility.SetDirty(tool);
            }

            return tool;
        }

        private Equipment GenerateEquipmentAsset(Equipment flintEquipment, Item itemAsset, string tierName)
        {
            var equipment = StaticDataCache<Equipment>.Get().FirstOrDefault(e => e.item == itemAsset);
            var isNewAsset = equipment == null;

            if (isNewAsset)
            {
                if (!Settings.allowNewStaticData)
                {
                    ShowError("A new item of static data was created when you've disallowed this behaviour. If you're generating new content, then tick the allowNewStaticData box. If not, then something has gone wrong and we're aborting early.");
                    throw new Exception($"Error - duplicate {itemAsset.DisplayName}");
                }
                equipment = ScriptableObject.CreateInstance<Equipment>();
            }

            StaticDataHelper.CloneTemplate(flintEquipment, equipment);

            var levelReq = equipment.levelRequirement;
            levelReq.level = Settings.GetLevelRequirement(itemAsset.tier);

            var visibleMeshes = new List<AssetReferenceT<EquipmentMeshAndMaterials>>();
            foreach (var assetRef in flintEquipment.visibleMeshes)
            {
                var flintMeshName = assetRef.editorAsset.name;
                flintMeshName = flintMeshName.Replace("Roundknife", "Knife"); // Hack
                var newMeshName = flintMeshName.Replace("T0", $"T{itemAsset.tier}") + $"_{itemAsset.rarity}";
                var meshesPath = Path.GetDirectoryName(AssetDatabase.GetAssetPath(assetRef.editorAsset));
                var newMeshAssetGuid = AssetDatabase.AssetPathToGUID($@"{meshesPath}\\{newMeshName}.asset");

                if (string.IsNullOrEmpty(newMeshAssetGuid))
                {
                    LogWarning(
                        $"Couldn't find a EquipmentMeshAndMaterial named {newMeshName}. The {itemAsset.DisplayName} will use the {flintMeshName} mesh in-game.");
                    visibleMeshes.Add(assetRef);
                }
                else
                {
                    visibleMeshes.Add(new AssetReferenceT<EquipmentMeshAndMaterials>(newMeshAssetGuid));
                }
            }

            equipment.item = itemAsset;
            equipment.levelRequirement = levelReq;
            equipment.visibleMeshes = visibleMeshes;

            if (isNewAsset)
            {
                equipment.SaveToFile();
            }
            else
            {
                EditorUtility.SetDirty(equipment);
            }

            return equipment;
        }

        private Item GenerateItemListItemAsset(ItemList itemList)
        {
            var item = StaticDataCache<Item>.Get().FirstOrDefault(i => i.itemList == itemList);
            var isNewAsset = item == null;

            if (isNewAsset)
            {
                if (!Settings.allowNewStaticData)
                {
                    ShowError("A new item of static data was created when you've disallowed this behaviour. If you're generating new content, then tick the allowNewStaticData box. If not, then something has gone wrong and we're aborting early.");
                    throw new Exception($"Error - duplicate {itemList.DisplayName}");
                }
                item = ScriptableObject.CreateInstance<Item>();
            }

            var output = itemList.possibilities[0].itemStacks[0].item;

            item.itemName = itemList.listName;
            item.iconAssetName = output.iconAssetName;
            item.tier = output.tier;
            item.tag = output.tag;
            item.rarity = output.rarity;
            item.compendiumEntry = true;
            item.itemList = itemList;
            item.editorDisplayName = itemList.editorDisplayName;

            if (isNewAsset)
            {
                item.SaveToFile();
            }
            else
            {
                EditorUtility.SetDirty(item);
            }

            return item;
        }

        private ItemList GenerateItemListAsset(Item inputItem)
        {
            var noUpgradeItem = _itemMap[new ItemMapKey { Rarity = inputItem.rarity, Tier = inputItem.tier + 1 }];

            var nextRarityInt = (int)inputItem.rarity + 1;
            var upgradeItem = nextRarityInt < Enum.GetValues(typeof(Rarity)).Length
                ? _itemMap[new ItemMapKey { Rarity = (Rarity)nextRarityInt, Tier = inputItem.tier + 1 }]
                : null;

            var listEditorName = $"Upgraded {inputItem.DisplayName}";
            var itemList = StaticDataCache<ItemList>.Get().FirstOrDefault(l => l.editorDisplayName == listEditorName);
            var isNewAsset = itemList == null;

            if (isNewAsset)
            {
                if (!Settings.allowNewStaticData)
                {
                    ShowError("A new item of static data was created when you've disallowed this behaviour. If you're generating new content, then tick the allowNewStaticData box. If not, then something has gone wrong and we're aborting early.");
                    throw new Exception($"Error - duplicate {inputItem.DisplayName}");
                }
                itemList = ScriptableObject.CreateInstance<ItemList>();
            }

            itemList.listName = noUpgradeItem.itemName;
            itemList.editorDisplayName = listEditorName;

            itemList.possibilities = new List<ItemList.Possibility>();
            var upgradeChance = Settings.GetUpgradeChance(inputItem.rarity);
            var noUpgradeOutcome = new ItemList.Possibility
            {
                probability = 1 - upgradeChance,
                itemStacks = new List<Stack> { new(noUpgradeItem, 1) }
            };
            itemList.possibilities.Add(noUpgradeOutcome);

            if (upgradeItem != null)
            {
                var upgradeOutcome = new ItemList.Possibility
                {
                    probability = upgradeChance,
                    itemStacks = new List<Stack> { new(upgradeItem, 1) }
                };
                itemList.possibilities.Add(upgradeOutcome);
            }

            if (isNewAsset)
            {
                itemList.SaveToFile();
            }
            else
            {
                EditorUtility.SetDirty(itemList);
            }

            return itemList;
        }

        private Crafting GenerateCraftingRecipeAsset(Item inputItem, Item outputItemList)
        {
            var recipe = StaticDataCache<Crafting>.Get()
                .FirstOrDefault(c => c.output?.Count > 0
                                     && c.output[0].item == outputItemList
                                     && c.IsCraftRecipe);
            var isNewAsset = recipe == null;

            if (isNewAsset)
            {
                if (!Settings.allowNewStaticData)
                {
                    ShowError("A new item of static data was created when you've disallowed this behaviour. If you're generating new content, then tick the allowNewStaticData box. If not, then something has gone wrong and we're aborting early.");
                    throw new Exception($"Error - duplicate {inputItem.DisplayName}");
                }
                recipe = Object.Instantiate(Settings.craftingRecipeTemplate);
            }

            StaticDataHelper.CloneTemplate(Settings.craftingRecipeTemplate, recipe);

            var tier = outputItemList.tier;

            var input = new List<InputStack> { new(inputItem, 1) };
            var additionalInputItems = Settings.GetTierInfo(tier).additionalCraftCost;
            if (additionalInputItems == null || additionalInputItems.Count == 0)
            {
                LogWarning(
                    $"No extra input items were specified to make a {outputItemList.DisplayName}. Is this intentional?");
            }
            else
            {
                input.AddRange(additionalInputItems);
            }

            recipe.output = new List<Stack> { new(outputItemList, 1) };
            recipe.input = input;
            recipe.actionsRequired = Settings.GetTierInfo(tier).actionsRequired;
            recipe.staminaRequired = new PointGroupPicker { obj = Settings.GetTierInfo(tier).staminaRequired.obj };
            recipe.buildingRequired.tier = tier;
            recipe.levelsRequired[0] = new SkillAndLevel
            {
                level = Settings.GetLevelRequirement(tier),
                skill = recipe.levelsRequired[0].skill
            };
            recipe.toolsRequired[0] = new ToolAndTier { tool = recipe.toolsRequired[0].tool, tier = tier };
            recipe.editorDisplayName = null;

            recipe.experiencePerProgress = new Crafting.ExpPerProgress() { skill = recipe.levelsRequired[0].skill };
            recipe.experiencePerProgress.CalculateAutoExp(recipe);

            if (isNewAsset)
            {
                recipe.SaveToFile();
            }
            else
            {
                EditorUtility.SetDirty(recipe);
            }

            return recipe;
        }

        private Crafting GenerateT1CraftingRecipe(Item t1Item)
        {
            var recipe = StaticDataCache<Crafting>.Get()
                .FirstOrDefault(c => c.output?.Count > 0
                                     && c.output[0].item == t1Item
                                     && c.IsCraftRecipe);
            var isNewAsset = recipe == null;

            if (isNewAsset)
            {
                if (!Settings.allowNewStaticData)
                {
                    ShowError("A new item of static data was created when you've disallowed this behaviour. If you're generating new content, then tick the allowNewStaticData box. If not, then something has gone wrong and we're aborting early.");
                    throw new Exception($"Error - duplicate {t1Item.DisplayName}");
                }
                recipe = Object.Instantiate(Settings.craftingRecipeTemplate);
            }

            StaticDataHelper.CloneTemplate(Settings.craftingRecipeTemplate, recipe);

            recipe.output = new List<Stack> { new(t1Item, 1) };
            recipe.input = new List<InputStack>(Settings.GetTierInfo(1).additionalCraftCost);
            ;
            recipe.actionsRequired = Settings.GetTierInfo(1).actionsRequired;
            recipe.staminaRequired = new PointGroupPicker { obj = Settings.GetTierInfo(1).staminaRequired.obj };
            recipe.buildingRequired.tier = 1;
            recipe.levelsRequired[0] = new SkillAndLevel
            {
                level = Settings.GetLevelRequirement(1),
                skill = recipe.levelsRequired[0].skill
            };
            recipe.toolsRequired[0] = new ToolAndTier { tool = recipe.toolsRequired[0].tool, tier = 1 };
            recipe.editorDisplayName = null;

            recipe.experiencePerProgress = new Crafting.ExpPerProgress() { skill = recipe.levelsRequired[0].skill };
            recipe.experiencePerProgress.CalculateAutoExp(recipe);

            if (isNewAsset)
            {
                recipe.SaveToFile();
            }
            else
            {
                EditorUtility.SetDirty(recipe);
            }

            return recipe;
        }

        private Crafting GenerateScrapRecipe(Item itemAsset)
        {
            var recipe = StaticDataCache<Crafting>.Get()
                .FirstOrDefault(c => c.input?.Count > 0
                                     && c.input[0].item == itemAsset
                                     && c.IsScrapRecipe);
            var isNewAsset = recipe == null;

            if (isNewAsset)
            {
                if (!Settings.allowNewStaticData)
                {
                    ShowError("A new item of static data was created when you've disallowed this behaviour. If you're generating new content, then tick the allowNewStaticData box. If not, then something has gone wrong and we're aborting early.");
                    throw new Exception($"Error - duplicate {itemAsset.DisplayName}");
                }
                recipe = Object.Instantiate(Settings.scrapRecipeTemplate);
            }

            StaticDataHelper.CloneTemplate(Settings.scrapRecipeTemplate, recipe);

            var tier = itemAsset.tier;
            var input = new List<InputStack> { new(itemAsset, 1, 1) };

            recipe.input = input;
            recipe.output = new List<Stack> { Settings.GetScrapStack(tier, itemAsset.rarity) };
            recipe.editorDisplayName = $"Scrap {itemAsset.editorDisplayName}";

            if (isNewAsset)
            {
                recipe.SaveToFile();
            }
            else
            {
                EditorUtility.SetDirty(recipe);
            }

            return recipe;
        }

        private Crafting GenerateRerollRecipeAsset(Item inputItem, Item rerollItemList)
        {
            var recipe = StaticDataCache<Crafting>.Get()
                .FirstOrDefault(c => c.output?.Count > 0
                                     && c.output[0].item == rerollItemList
                                     && c.IsRerollRecipe);
            var isNewAsset = recipe == null;

            if (isNewAsset)
            {
                if (!Settings.allowNewStaticData)
                {
                    ShowError("A new item of static data was created when you've disallowed this behaviour. If you're generating new content, then tick the allowNewStaticData box. If not, then something has gone wrong and we're aborting early.");
                    throw new Exception($"Error - duplicate {inputItem.DisplayName}");
                }
                recipe = Object.Instantiate(Settings.rerollRecipeTemplate);
            }

            StaticDataHelper.CloneTemplate(Settings.rerollRecipeTemplate, recipe);

            var tier = rerollItemList.tier;
            var input = new List<InputStack> { new(inputItem, 1) };
            var additionalInputItems = Settings.GetRerollAdditionalCosts(tier, inputItem.rarity);
            if (additionalInputItems == null || additionalInputItems.Count == 0)
            {
                LogWarning(
                    $"No extra input items were specified to make reroll a {inputItem.DisplayName}. Is this intentional?");
            }
            else
            {
                input.AddRange(additionalInputItems);
            }

            recipe.output = new List<Stack> { new(rerollItemList, 1) };
            recipe.input = input;
            recipe.editorDisplayName = $"Reroll {inputItem.DisplayName}";

            if (isNewAsset)
            {
                recipe.SaveToFile();
            }
            else
            {
                EditorUtility.SetDirty(recipe);
            }

            return recipe;
        }

        private Weapon GenerateWeaponAsset(Weapon flintWeapon, Item itemAsset)
        {
            var weapon = StaticDataCache<Weapon>.Get().FirstOrDefault(w => w.item == itemAsset);
            var isNewAsset = weapon == null;

            if (isNewAsset)
            {
                if (!Settings.allowNewStaticData)
                {
                    ShowError("A new item of static data was created when you've disallowed this behaviour. If you're generating new content, then tick the allowNewStaticData box. If not, then something has gone wrong and we're aborting early.");
                    throw new Exception($"Error - duplicate {itemAsset.DisplayName}");
                }
                weapon = ScriptableObject.CreateInstance<Weapon>();
            }

            StaticDataHelper.CloneTemplate(flintWeapon, weapon);

            var damage = Settings.GetMinMaxDamage(itemAsset.tier, itemAsset.rarity);

            weapon.item = itemAsset;
            weapon.tier = itemAsset.tier + 1;
            weapon.minDamage = damage.x;
            weapon.maxDamage = damage.y;

            if (isNewAsset)
            {
                weapon.SaveToFile();
            }
            else
            {
                EditorUtility.SetDirty(weapon);
            }

            return weapon;
        }

        private void ShowError(string error)
        {
            EditorUtility.DisplayDialog("Error", error, "OK");
        }

        private void ShowInfo(string info)
        {
            EditorUtility.DisplayDialog("Info", info, "OK");
        }

        private void LogWarning(string warning)
        {
            _warningCount++;
            Debug.LogWarning(warning);
        }
    }
}
#endif