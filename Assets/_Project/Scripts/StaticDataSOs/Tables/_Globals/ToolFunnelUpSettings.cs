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
    public class ToolFunnelUpSettings : ScriptableObject
    {
        [Serializable]
        public struct TierInfo
        {
            public string name;
            public int powerAtCommon;
            [MinMaxSlider(0, 50)]
            public Vector2Int damageAtCommon;
            public int actionsRequired;
            public PointGroupPicker staminaRequired;
            public List<InputStack> additionalCraftCost;
            public Item scrapItem;
        }

        [Serializable]
        public struct UpgradeInfo
        {
            [HorizontalGroup, LabelWidth(100), LabelText("Upgrade To")]
            public Rarity rarity;

            [HorizontalGroup(width: 150), LabelText("@this.chanceText")]
            public float chance;

            [HorizontalGroup(width: 150), LabelWidth(110)]
            public int powerIncrease;
            private string chanceText => $"{chance * 100:0.####}%";
        }

        [Serializable]
        public struct RarityInfo
        {
            public Rarity rarity;
            public int scrapCount;
            [DisableIf(nameof(rarity), Rarity.Mythic)]
            public int rerollScrapCost;
            [DisableIf(nameof(rarity), Rarity.Mythic)]
            public int rerollExtraCostCount;
        }

        public bool allowNewStaticData;

        public Crafting craftingRecipeTemplate;
        public Crafting scrapRecipeTemplate;
        public Crafting rerollRecipeTemplate;
        public string rerollExtraCostItemTag;

        [ListDrawerSettings(ListElementLabelName = "name")]
        public List<TierInfo> tiers;

        public List<UpgradeInfo> upgrades;

        [ListDrawerSettings(ListElementLabelName = "rarity")]
        public List<RarityInfo> rarityData;

        public int generateUpToTier;

        [ValueDropdown(nameof(GetAllToolTypes), IsUniqueList = true, DrawDropdownForListElements = false)]
        public List<ToolType> toolsToGenerate;

        public TierInfo GetTierInfo(int tier)
        {
            return tiers[tier - 1];
        }

        public int GetToolPower(int tier, Rarity rarity)
        {
            var rarityInt = (int)rarity;
            if (rarityInt <= 0)
            {
                Debug.LogError("Invalid rarity.");
                return -1;
            }

            var power = GetTierInfo(tier).powerAtCommon;
            for (int r = (int)Rarity.Uncommon; r <= rarityInt; r++)
            {
                var info = upgrades.First(u => (int)u.rarity == r);
                power += info.powerIncrease;
            }

            return power;
        }

        public Vector2Int GetMinMaxDamage(int tier, Rarity rarity)
        {
            var tierInfo = GetTierInfo(tier);
            var minMax = tierInfo.damageAtCommon;
            var powerIncrease = GetToolPower(tier, rarity) - tierInfo.powerAtCommon;

            minMax.x += powerIncrease;
            minMax.y += powerIncrease;
            return minMax;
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

        public RarityInfo GetRarityInfo(Rarity rarity)
        {
            return rarityData.First(r => r.rarity == rarity);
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

        private IEnumerable GetAllToolTypes()
        {
            return StaticDataCache<ToolType>.Get();
        }
    }
}