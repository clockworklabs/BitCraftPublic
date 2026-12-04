#if ODIN_INSPECTOR
using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using UnityEditor;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class TrinketRarityBatchAction : BatchAction
    {
        private readonly (Rarity rarity, string suffix, float multiplier)[] _rarityTargets =
        {
            (Rarity.Uncommon, "II", 1.10f),
            (Rarity.Rare, "III", 1.20f),
            (Rarity.Epic, "IV", 1.30f),
            (Rarity.Legendary, "V", 1.40f),
            (Rarity.Mythic, "VI", 1.50f)
        };

        private int _warningCount;

        protected override string Description =>
            "Finds all Items tagged 'Trinket' and creates Uncommon through Mythic variants. " +
            "Each variant gets a matching Equipment entry with base-relative stat scaling.";

        protected override void Execute()
        {
            StaticDataCache.RefreshAll();

            _warningCount = 0;
            var processedCount = 0;

            var baseTrinkets = StaticDataCache<Item>.Get()
                .Where(item => item.tag == "Trinket")
                .OrderBy(item => item.itemName)
                .ToList();

            foreach (var baseItem in baseTrinkets)
            {
                if (!TryGetBaseEquipment(baseItem, out var baseEquipment))
                {
                    continue;
                }

                foreach (var target in _rarityTargets)
                {
                    var generatedItem = GenerateItemAsset(baseItem, target.rarity, target.suffix);
                    GenerateEquipmentAsset(baseEquipment, generatedItem, target.multiplier);
                    processedCount++;
                }
            }

            AssetDatabase.SaveAssets();

            var message =
                $"Processed {baseTrinkets.Count} Trinket items and generated or updated {processedCount} rarity variants.";
            if (_warningCount > 0)
            {
                message += $" Completed with {_warningCount} warnings. Check the Unity Console for details.";
            }

            ShowInfo(message);
        }

        private bool TryGetBaseEquipment(Item baseItem, out Equipment baseEquipment)
        {
            baseEquipment = StaticDataCache<Equipment>.Get().FirstOrDefault(equipment => equipment.item == baseItem);
            if (baseEquipment != null)
            {
                return true;
            }

            LogWarning(
                $"Skipping trinket '{baseItem.DisplayName}' because it has no Equipment entry using that item as its base reference.");
            return false;
        }

        private Item GenerateItemAsset(Item baseItem, Rarity rarity, string romanSuffix)
        {
            var itemName = $"{baseItem.itemName} ({romanSuffix})";
            var item = StaticDataCache<Item>.Get().FirstOrDefault(existing =>
                existing.itemName == itemName && existing.rarity == rarity);
            var isNewAsset = item == null;

            if (isNewAsset)
            {
                item = ScriptableObject.CreateInstance<Item>();
            }

            StaticDataHelper.CloneTemplate(baseItem, item);

            item.itemName = itemName;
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

        private Equipment GenerateEquipmentAsset(Equipment baseEquipment, Item generatedItem, float multiplier)
        {
            var equipment = StaticDataCache<Equipment>.Get().FirstOrDefault(existing => existing.item == generatedItem);
            var isNewAsset = equipment == null;

            if (isNewAsset)
            {
                equipment = ScriptableObject.CreateInstance<Equipment>();
            }

            StaticDataHelper.CloneTemplate(baseEquipment, equipment);

            equipment.item = generatedItem;
            equipment.stats = CloneScaledStats(baseEquipment.stats, multiplier);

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

        private static List<Buff.BuffStat> CloneScaledStats(List<Buff.BuffStat> baseStats, float multiplier)
        {
            if (baseStats == null)
            {
                return null;
            }

            var scaledStats = new List<Buff.BuffStat>(baseStats.Count);
            foreach (var baseStat in baseStats)
            {
                var scaledStat = baseStat;
                scaledStat.value = baseStat.value * multiplier;
                scaledStats.Add(scaledStat);
            }

            return scaledStats;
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
