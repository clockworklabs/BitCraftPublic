using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private sealed partial class InteractionIndex
        {
            private IEnumerable<object> AddUnplacedChestPanels(HashSet<int> placedChests)
            {
                var db = connection.Db;
                foreach (var chest in db.LootChestDesc.Iter())
                {
                    yield return null;
                    if (!placedChests.Contains(chest.Id)) AddChestPanel(chest.Id);
                }
            }

            private void AddChestPanel(int chestId)
            {
                var db = connection.Db;
                var chest = db.LootChestDesc.Id.Find(chestId);
                if (chest == null) return;

                var rarity = db.ChestRarityDesc.Id.Find(chest.ChestRarity);
                var eligibleRarities = rarity?.LootRarities.Where(entry => entry.Probability > 0).Select(entry => entry.Rarity).ToHashSet();
                var loot = chest.LootTables.Select(id => db.LootTableDesc.Id.Find(id))
                    .Where(table => table != null && (eligibleRarities == null || eligibleRarities.Contains(table.LootRarity)))
                    .SelectMany(table => table.LootItemStacks);
                Add("Loot a chest", outputs: Rolled(loot.Where(stack => stack.ItemStack?.ItemType == ItemType.Item)),
                    label: rarity?.Name ?? "Ruins chest", order: 12);
            }
        }
    }
}