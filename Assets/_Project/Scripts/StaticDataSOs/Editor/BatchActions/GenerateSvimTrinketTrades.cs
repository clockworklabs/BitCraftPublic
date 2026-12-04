#if ODIN_INSPECTOR
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using UnityEditor;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class GenerateSvimTrinketTrades : BatchAction
    {
        private static readonly Dictionary<string, int> DoubloonCostBySuffix = new()
        {
            ["II"] = 300,
            ["III"] = 1000,
            ["IV"] = 3500,
            ["V"] = 12500,
            ["VI"] = 50000
        };

        private static readonly Dictionary<string, string> PreviousSuffixBySuffix = new()
        {
            ["II"] = "",
            ["III"] = "II",
            ["IV"] = "III",
            ["V"] = "IV",
            ["VI"] = "V"
        };

        protected override string Description =>
            "Creates or updates Svim TravelerTradeOrders for Trinket upgrades (II) through (VI). " +
            "Each trade offers the trinket and costs Uncharted Doubloons plus the previous trinket tier.";

        protected override void Execute()
        {
            StaticDataCache.RefreshAll();

            var unchartedDoubloon = StaticDataCache<Item>.Get()
                .FirstOrDefault(item => item.itemName == "Uncharted Doubloon");
            if (unchartedDoubloon == null)
            {
                EditorUtility.DisplayDialog("Error", "Could not find the Item 'Uncharted Doubloon'.", "OK");
                return;
            }

            var generatedCount = 0;
            var trinketVariants = StaticDataCache<Item>.Get()
                .Where(item => item.tag == "Trinket")
                .Where(item => TryGetSuffix(item.itemName, out _))
                .OrderBy(item => item.itemName)
                .ToList();

            foreach (var trinket in trinketVariants)
            {
                if (!TryGetSuffix(trinket.itemName, out var suffix))
                {
                    continue;
                }

                var previousTrinket = FindPreviousTrinket(trinket, suffix);
                if (previousTrinket == null)
                {
                    Debug.LogWarning($"Skipping {trinket.DisplayName}: could not find the previous trinket tier needed for cost.");
                    continue;
                }

                var order = StaticDataCache<TravelerTradeOrder>.Get()
                    .FirstOrDefault(existing =>
                        existing.traveler == NpcType.Svim &&
                        existing.offer is { Count: 1 } &&
                        existing.offer[0].type == ItemType.Item &&
                        existing.offer[0].item == trinket);

                var isNewAsset = order == null;
                if (isNewAsset)
                {
                    order = ScriptableObject.CreateInstance<TravelerTradeOrder>();
                }

                order.startingStock = -1;
                order.alwaysOffered = true;
                order.traveler = NpcType.Svim;
                order.offer = new List<Stack> { new(trinket, 1) };
                order.cost = new List<Stack>
                {
                    new(unchartedDoubloon, DoubloonCostBySuffix[suffix]),
                    new(previousTrinket, 1)
                };
                order.levelRequirements = new List<SkillAndLevel>();
                order.hideIfRequirementsAreNotMet = false;
                order.achievementRequirements = new List<Achievement>();
                order.blockingKnowledges = new List<SecondaryKnowledge>();
                order.hideWithBlockingKnowledges = false;
                order.requiredKnowledges = new List<SecondaryKnowledge>();
                order.hideWithoutRequiredKnowledge = false;

                if (isNewAsset)
                {
                    order.SaveToFile();
                }
                else
                {
                    EditorUtility.SetDirty(order);
                }

                generatedCount++;
            }

            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("Info", $"Generated or updated {generatedCount} Svim trinket trade orders.", "OK");
        }

        private static Item FindPreviousTrinket(Item currentTrinket, string suffix)
        {
            var baseName = currentTrinket.itemName[..^($" ({suffix})".Length)];
            var previousSuffix = PreviousSuffixBySuffix[suffix];
            var previousName = string.IsNullOrEmpty(previousSuffix)
                ? baseName
                : $"{baseName} ({previousSuffix})";

            return StaticDataCache<Item>.Get().FirstOrDefault(item =>
                item.tag == "Trinket" &&
                item.itemName == previousName);
        }

        private static bool TryGetSuffix(string itemName, out string suffix)
        {
            suffix = "";
            var start = itemName.LastIndexOf(" (", System.StringComparison.Ordinal);
            if (start < 0 || !itemName.EndsWith(")", System.StringComparison.Ordinal))
            {
                return false;
            }

            suffix = itemName[(start + 2)..^1];
            return DoubloonCostBySuffix.ContainsKey(suffix);
        }
    }
}
#endif
