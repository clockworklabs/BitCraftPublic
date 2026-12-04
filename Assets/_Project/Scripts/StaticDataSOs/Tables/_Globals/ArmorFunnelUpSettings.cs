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
    public class ArmorFunnelUpSettings : ScriptableObject
    {
        [Serializable]
        public struct TierInfo
        {
            public string metalName;
            public string fabricName;
            public float powerBonusAtCommon;
            public PointGroupPicker craftStaminaCost;
            public int actionsRequired;
            public ClothingMask clothHeadMask;
            public ClothingMask leatherHeadMask;
            public ClothingMask metalHeadMask;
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

        [Serializable]
        public struct SlotInfo
        {
            public EquipmentSlotType slot;

            [LabelWidth(200), InfoBox("Multiplies both re-roll scrap cost and scrapping output amount.")]
            public int scrapMultiplier;

            public string GetLabel() => $"{slot}: x{scrapMultiplier}";
        }

        public List<Item> baseItems;

        public bool allowNewStaticData;

        [FoldoutGroup("Rerolling")]
        public Crafting scrapRecipeTemplate;
        [FoldoutGroup("Rerolling")]
        public Crafting rerollRecipeTemplate;
        [FoldoutGroup("Rerolling")]
        public string rerollExtraCostItemTag;

        [FoldoutGroup("Misc Options")]
        [InfoBox("If a crafting recipe has an input of tier = -1, then keep that input there and don't remove it. Tiered inputs will always be recalculated though.")]
        public bool dontRemoveUntieredInputs;

        [ListDrawerSettings(ListElementLabelName = "GetLabel")]
        public List<TierInfo> tiers;

        public List<UpgradeInfo> upgrades;

        [ListDrawerSettings(ListElementLabelName = "rarity")]
        public List<RarityInfo> rarityData;

        [ListDrawerSettings(ListElementLabelName = "GetLabel")]
        public List<SlotInfo> slotData;

        public int generateUpToTier;

        public TierInfo GetTierInfo(int tier)
        {
            return tiers[tier - 1];
        }

        public RarityInfo GetRarityInfo(Rarity rarity)
        {
            return rarityData.First(r => r.rarity == rarity);
        }

        public SlotInfo GetSlotInfo(EquipmentSlotType slot)
        {
            return slotData.First(s => s.slot == slot);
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

            Debug.LogError($"Armor funnel up only works with 'Rough' or 'Ferralith' items. The name '{baseName}' isn't supported.");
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

            var stat = (power + 1.0f) * basePower;
            return (float)Math.Round(stat, 4);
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

        public ClothingMask GetHairMask(Item clothingItem, out string warning)
        {
            var itemTag = clothingItem.tag;
            var tier = clothingItem.tier;

            warning = null;
            if (itemTag.Contains("Cloth", StringComparison.InvariantCultureIgnoreCase))
            {
                return GetTierInfo(tier).clothHeadMask;
            }
            if (itemTag.Contains("Leather", StringComparison.InvariantCultureIgnoreCase))
            {
                return GetTierInfo(tier).leatherHeadMask;
            }
            if (itemTag.Contains("Metal", StringComparison.InvariantCultureIgnoreCase))
            {
                return GetTierInfo(tier).metalHeadMask;
            }

            warning =
                $"Couldn't find a ClothMask for {clothingItem.editorDisplayName}. Its tag should have a 'Cloth', 'Leather', or 'Metal' in it. Instead, its tag is '{itemTag}'";
            return ClothingMask.None;
        }

        public Stack GetScrapStack(int tier, Rarity rarity, EquipmentSlotType slot)
        {
            var tierInfo = GetTierInfo(tier);
            var rarityInfo = GetRarityInfo(rarity);
            var slotInfo = GetSlotInfo(slot);
            return new Stack(tierInfo.scrapItem, rarityInfo.scrapCount * slotInfo.scrapMultiplier);
        }

        public List<InputStack> GetRerollAdditionalCosts(int tier, Rarity rarity, EquipmentSlotType slot)
        {
            var tierInfo = GetTierInfo(tier);
            var rarityInfo = GetRarityInfo(rarity);
            var slotInfo = GetSlotInfo(slot);

            var scrapStack = new InputStack(tierInfo.scrapItem, rarityInfo.rerollScrapCost * slotInfo.scrapMultiplier, 1);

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