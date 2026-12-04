using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

namespace BitCraft.StaticData
{
    public class WeaponFunnelUpSettings : ScriptableObject
    {
        [Serializable]
        public struct TierInfo
        {
            public string metalName;
            public string fabricName;
            public float powerBonusAtCommon;
            public PointGroupPicker craftStaminaCost;
            public int actionsRequired;
            public Item scrapItem;

            public string GetLabel() => $"{metalName} / {fabricName}";
        }

        [Serializable]
        public struct UpgradeInfo
        {
            [HorizontalGroup, LabelWidth(100), LabelText("Upgrade To")] public Rarity rarity;
            [HorizontalGroup(width: 150), LabelText("@this.chanceText")] public float chance;
            [HorizontalGroup(width: 150), LabelWidth(110)] public float powerIncrease;
            private string chanceText => $"{chance * 100:0.####}%";
        }

        [Serializable]
        public struct RarityInfo
        {
            public Rarity rarity;

            [LabelWidth(200)]
            public int scrapCount;
            [DisableIf(nameof(rarity), Rarity.Mythic), LabelWidth(200)]
            public int rerollScrapCost;
            [DisableIf(nameof(rarity), Rarity.Mythic), LabelWidth(200)]
            public int rerollExtraCostCount;
        }

        public List<Item> baseItems;

        public bool allowNewStaticData;

        public Crafting scrapRecipeTemplate;
        public Crafting rerollRecipeTemplate;
        public string rerollExtraCostItemTag;

        [ListDrawerSettings(ListElementLabelName = "GetLabel")]
        public List<TierInfo> tiers;

        public List<UpgradeInfo> upgrades;

        [ListDrawerSettings(ListElementLabelName = "rarity")]
        public List<RarityInfo> rarityData;

        public int generateUpToTier;

        public TierInfo GetTierInfo(int tier)
        {
            return tiers[tier - 1];
        }

        public RarityInfo GetRarityInfo(Rarity rarity)
        {
            return rarityData.First(r => r.rarity == rarity);
        }

        public string GetUpgradedName(int tier, string baseName)
        {
            if (baseName.StartsWith("Rough"))
            {
                return baseName.Replace("Rough", GetTierInfo(tier).fabricName);
            }
            if (baseName.StartsWith("Ferralith"))
            {
                return baseName.Replace("Ferralith", GetTierInfo(tier).metalName);
            }

            Debug.LogError($"Weapon funnel up only works with 'Rough' or 'Ferralith' items. The name '{baseName}' isn't supported.");
            return null;
        }

        public float GetStatPower(int tier, Rarity rarity, float basePower)
        {
            var rarityInt = (int)rarity;
            if (rarityInt <= 0)
            {
                Debug.LogError("Invalid rarity.");
                return -1;
            }

            var power = GetTierInfo(tier).powerBonusAtCommon;
            for (int r = (int)Rarity.Uncommon; r <= rarityInt; r++)
            {
                var info = upgrades.First(u => (int)u.rarity == r);
                power += info.powerIncrease;
            }

            return (power + 1.0f) * basePower;
        }

        public int GetLevelRequirement(int tier)
        {
            if (tier == 1)
            {
                return 1;
            }
            return tier * 10;
        }

        public float GetUpgradeChance(Rarity currentRarity)
        {
            var nextRarity = (int)currentRarity + 1;
            var highestRarityInt = Enum.GetValues(typeof(Rarity)).Cast<int>().Last();

            if (nextRarity > highestRarityInt || nextRarity <= (int)Rarity.Common)
            {
                return 0;
            }

            return upgrades.First(u => (int)u.rarity == nextRarity).chance;
        }

        public Stack GetScrapStack(int tier, Rarity rarity)
        {
            var tierInfo = GetTierInfo(tier);
            var rarityInfo = GetRarityInfo(rarity);
            return new Stack(tierInfo.scrapItem, rarityInfo.scrapCount);
        }

        public List<InputStack> GetRerollAdditionalCosts(int tier, Rarity rarity)
        {
            var tierInfo = GetTierInfo(tier);
            var rarityInfo = GetRarityInfo(rarity);

            var scrapStack = new InputStack(tierInfo.scrapItem, rarityInfo.rerollScrapCost, 1);

            var extraCostItem = StaticDataCache<Item>.Get()
                .FirstOrDefault(i => i.tier == tier && i.tag == rerollExtraCostItemTag);
            if (extraCostItem == null)
            {
                Debug.LogError($"Couldn't find additional reroll cost for tier {tier} and rarity {rarity}. " +
                               $"No tier '{tier}' item with tag '{rerollExtraCostItemTag}' found.");
                return null;
            }

            var extraCostStack = new InputStack(extraCostItem, rarityInfo.rerollExtraCostCount, 1);
            return new List<InputStack> { scrapStack, extraCostStack };
        }
    }
}