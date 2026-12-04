#if ODIN_INSPECTOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BitCraft.UI.Randy;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Object = UnityEngine.Object;
using Rarity = BitCraft.Spacetime.Rarity;

namespace BitCraft.StaticData
{
    public class ArmorFunnelUp : BatchAction
    {
        private struct ItemMapKey : IEquatable<ItemMapKey>
        {
            public int Tier;
            public Rarity Rarity;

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

        protected override string Description =>
            "Creates the static data entries necessary for tiered armor content. " +
            "Specifically, this creates the Item, Equipment, Crafting Recipe, " +
            "Collectible, and ItemList entries for however many tiers you want to generate. ";

        [EnableGUI, ShowInInspector, PropertyOrder(-1), InlineEditor]
        public ArmorFunnelUpSettings Settings => StaticDataHelper.LoadGlobal<ArmorFunnelUpSettings>();

        private int _warningCount;

        private Dictionary<ItemMapKey, Item> _itemMap;
        private Dictionary<ItemMapKey, Item> _rerollMap; // Maps <tier, rarity> to the itemList for re-rolling.

        protected override void Execute()
        {
            StaticDataCache.RefreshAll();

            _warningCount = 0;

            foreach (var baseItem in Settings.baseItems)
            {
                Generate(baseItem);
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

        private void Generate(Item baseItem)
        {
            _itemMap = new Dictionary<ItemMapKey, Item>();
            _rerollMap = new Dictionary<ItemMapKey, Item>();

            var baseEquipment = StaticDataCache<Equipment>.Get()
                .FirstOrDefault(eq => eq.item == baseItem);
            if (baseEquipment == null)
            {
                ShowError(
                    $"Couldn't find Equipment that is a {baseEquipment.DisplayName}. Skipping this Armor entirely.");
                return;
            }

            var baseRecipe = StaticDataCache<Crafting>.Get()
                .FirstOrDefault(c => c.output?.FirstOrDefault().item == baseItem);
            if (baseRecipe == null)
            {
                ShowError(
                    $"Couldn't find a Crafting recipe that outputs a {baseItem.DisplayName}. Skipping this Armor entirely.");
                return;
            }

            var baseCollectible = StaticDataCache<Collectible>.Get()
                .FirstOrDefault(c => c.deed == baseItem);
            if (baseRecipe == null)
            {
                ShowError(
                    $"Couldn't find a Collectible with a deed of {baseItem.DisplayName}. Skipping this Armor entirely.");
                return;
            }

            var baseClothing = StaticDataCache<Clothing>.Get().FirstOrDefault(c => c.collectible == baseCollectible);

            for (int tier = Settings.generateUpToTier; tier >= 1; tier--)
            {
                foreach (var r in Enum.GetValues(typeof(Rarity)))
                {
                    var rarity = (Rarity)r;
                    if (rarity == Rarity.Default)
                    {
                        continue;
                    }

                    // Ignore impossible items, e.g. Mythic tier 1 armor.
                    if ((int)rarity > tier)
                    {
                        continue;
                    }

                    var item = GenerateItemAsset(tier, baseItem, rarity);
                    _itemMap.Add(new ItemMapKey { Rarity = rarity, Tier = tier }, item);

                    var equipment = GenerateEquipmentAsset(baseEquipment, item);
                    var collectible = GenerateCollectibleAsset(baseCollectible, item);

                    // No point in scrapping T1
                    if (tier > 1)
                    {
                        var scrapRecipe = GenerateScrapRecipe(item, baseEquipment);
                    }

                    if (baseClothing != null)
                    {
                        GenerateClothingAsset(baseClothing, collectible, item);
                    }

                    // Can be upgraded (not last tier).
                    if (tier < Settings.generateUpToTier)
                    {
                        var itemList = GenerateItemListAsset(item);
                        var itemListItem = GenerateItemListItemAsset(itemList);
                        var craftingRecipe = GenerateCraftingRecipeAsset(item, itemListItem, baseRecipe);
                        _rerollMap.Add(new ItemMapKey { Rarity = rarity, Tier = tier + 1 }, itemListItem);
                    }
                }
            }

            GenerateRerollRecipes(baseEquipment);
        }

        private void GenerateRerollRecipes(Equipment baseEquipment)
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
                    GenerateRerollRecipeAsset(item, rerollList, baseEquipment);
                }
            }
        }

        private Item GenerateItemAsset(int tier, Item baseItem, Rarity rarity)
        {
            var itemName = Settings.GetUpgradedName(tier, baseItem.itemName);
            var item = StaticDataCache<Item>.Get().FirstOrDefault(it => it.itemName == itemName && it.rarity == rarity);
            var isNewAsset = item == null;

            if (isNewAsset)
            {
                if (!Settings.allowNewStaticData)
                {
                    ShowError("A new item of static data was created when you've disallowed this behaviour. If you're generating new content, then tick the allowNewStaticData box. If not, then something has gone wrong and we're aborting early.");
                    throw new Exception($"Error - duplicate {tier} - {rarity} = {baseItem.DisplayName}");
                }
                item = ScriptableObject.CreateInstance<Item>();
            }

            StaticDataHelper.CloneTemplate(baseItem, item);

            item.itemName = itemName;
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

        private Collectible GenerateCollectibleAsset(Collectible baseCollectible, Item itemAsset)
        {
            var collectible = StaticDataCache<Collectible>.Get().FirstOrDefault(c => c.deed == itemAsset);
            var isNewAsset = collectible == null;

            if (isNewAsset)
            {
                if (!Settings.allowNewStaticData)
                {
                    ShowError("A new item of static data was created when you've disallowed this behaviour. If you're generating new content, then tick the allowNewStaticData box. If not, then something has gone wrong and we're aborting early.");
                    throw new Exception($"Error - duplicate {itemAsset.DisplayName}");
                }
                collectible = ScriptableObject.CreateInstance<Collectible>();
            }

            StaticDataHelper.CloneTemplate(baseCollectible, collectible);

            collectible.collectibleName = $"{itemAsset.itemName} ({itemAsset.rarity})";
            collectible.deed = itemAsset;
            collectible.modelAssetName = baseCollectible.modelAssetName;//.Replace("T1", $"T{itemAsset.tier}");
            collectible.variant = itemAsset.tier - 1;
            collectible.iconAssetName = baseCollectible.iconAssetName.Replace("T1", $"T{itemAsset.tier}");
            collectible.rarity = itemAsset.rarity;

            if (isNewAsset)
            {
                collectible.SaveToFile();
            }
            else
            {
                EditorUtility.SetDirty(collectible);
            }

            return collectible;
        }

        private Clothing GenerateClothingAsset(Clothing baseClothing, Collectible collectibleAsset, Item itemAsset)
        {
            var clothing = StaticDataCache<Clothing>.Get().FirstOrDefault(c => c.collectible == collectibleAsset);
            var isNewAsset = clothing == null;
            if (isNewAsset)
            {
                if (!Settings.allowNewStaticData)
                {
                    ShowError("A new item of static data was created when you've disallowed this behaviour. If you're generating new content, then tick the allowNewStaticData box. If not, then something has gone wrong and we're aborting early.");
                    throw new Exception($"Error - duplicate {itemAsset.DisplayName}");
                }
                clothing = ScriptableObject.CreateInstance<Clothing>();
            }

            StaticDataHelper.CloneTemplate(baseClothing, clothing);
            clothing.collectible = collectibleAsset;
            clothing.hairMask = Settings.GetHairMask(itemAsset, out var warning);
            if (warning != null)
            {
                LogWarning(warning);
            }

            if (isNewAsset)
            {
                clothing.SaveToFile();
            }
            else
            {
                EditorUtility.SetDirty(clothing);
            }

            return clothing;
        }

        private Equipment GenerateEquipmentAsset(Equipment baseEquipment, Item itemAsset)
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

            StaticDataHelper.CloneTemplate(baseEquipment, equipment);

            var levelReq = equipment.levelRequirement;
            levelReq.level = Settings.GetLevelRequirement(itemAsset.tier);

            var stats = new List<Buff.BuffStat>();
            foreach (var stat in equipment.stats)
            {
                var modifiedStat = stat;
                modifiedStat.value = Settings.GetStatPower(itemAsset.tier, itemAsset.rarity, stat.value);
                stats.Add(modifiedStat);
            }

            equipment.item = itemAsset;
            equipment.levelRequirement = levelReq;
            equipment.stats = stats;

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

        private Crafting GenerateCraftingRecipeAsset(Item inputItem, Item outputItemList, Crafting baseRecipe)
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
                recipe = Object.Instantiate(baseRecipe);
            }

            StaticDataHelper.CloneTemplate(baseRecipe, recipe);

            var tier = outputItemList.tier;
            var input = new List<InputStack> { new(inputItem, 1) };

            foreach (var baseInput in baseRecipe.input)
            {
                var inputName = Settings.GetUpgradedName(tier, baseInput.item.itemName);
                var additionalInput = StaticDataCache<Item>.Get().FirstOrDefault(i => i.itemName == inputName);
                if (additionalInput == null)
                {
                    LogWarning($"Couldn't find an item named {inputName} as an input for a {outputItemList.itemName}");
                    continue;
                }

                input.Add(new InputStack(additionalInput, baseInput.quantity, baseInput.discoveryScore));
            }

            if (!isNewAsset && Settings.dontRemoveUntieredInputs && recipe.input != null)
            {
                foreach (var originalInput in recipe.input)
                {
                    if (originalInput.item.tier == -1)
                    {
                        input.Add(originalInput);
                    }
                }
            }

            recipe.output = new List<Stack> { new(outputItemList, 1) };
            recipe.input = input;
            recipe.actionsRequired = Settings.GetTierInfo(tier).actionsRequired;
            recipe.staminaRequired = new PointGroupPicker { obj = Settings.GetTierInfo(tier).craftStaminaCost.obj };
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

        private Crafting GenerateScrapRecipe(Item itemAsset, Equipment baseEquipment)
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

            var slot = baseEquipment.slots.First();
            var tier = itemAsset.tier;
            var input = new List<InputStack> { new(itemAsset, 1, 1) };

            recipe.input = input;
            recipe.output = new List<Stack> { Settings.GetScrapStack(tier, itemAsset.rarity, slot) };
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

        private Crafting GenerateRerollRecipeAsset(Item inputItem, Item rerollItemList, Equipment baseEquipment)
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

            var slot = baseEquipment.slots.First();
            var tier = rerollItemList.tier;
            var input = new List<InputStack> { new(inputItem, 1) };
            var additionalInputItems = Settings.GetRerollAdditionalCosts(tier, inputItem.rarity, slot);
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