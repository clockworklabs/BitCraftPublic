using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private sealed partial class InteractionIndex
        {
            private IEnumerable<object> AddHuntPanels(Dictionary<int, HashSet<RelatedEntity>> sourcesByList)
            {
                var db = connection.Db;
                var contributionLoot = db.ContributionLootDesc.Iter().ToLookup(loot => loot.EnemyTypeId);
                foreach (var enemy in db.EnemyDesc.Iter())
                {
                    yield return null;
                    var source = One(Creature(enemy.EnemyType));
                    var drops = Valid(Rolled(enemy.ExtractedItemStacks)
                        .Concat(contributionLoot[enemy.EnemyType].SelectMany(loot => LootList(loot.ItemListId)))
                        // Contribution tiers can grant different amounts; this is a list of possible items.
                        .Select(drop => new RelatedEntity(drop.Type, drop.Id)))
                        .OrderBy(LootSortKey).ToArray();
                    var experience = new List<string>();
                    // The server awards the first configured experience stack for each point of damage dealt.
                    foreach (var xp in enemy.ExperiencePerDamageDealt.Take(1))
                    {
                        yield return null;
                        if (xp.Quantity > 0 && db.SkillDesc.Id.Find(xp.SkillId) is { } skill)
                            experience.Add($"{{0}} EXP: {{1}} per damage|~{skill.Name}|~{xp.Quantity}");
                    }

                    if (drops.Length > 0 || experience.Count > 0)
                        Add(enemy.Huntable ? "Hunt" : "Loot", source, drops, order: 10,
                            note: experience.Count > 0 ? string.Join("\n", experience) : null);
                    IndexLootSources(sourcesByList, enemy.ExtractedItemStacks.Where(roll => roll.Probability > 0).Select(roll => roll.ItemStack), source);
                    foreach (var loot in contributionLoot[enemy.EnemyType])
                    {
                        yield return null;
                        IndexLootList(sourcesByList, loot.ItemListId, source);
                    }
                }
            }

            private static (int Tier, int Rarity) LootSortKey(RelatedEntity drop) => drop.Type switch
            {
                EntityType.Item when ItemDesc.TryGet(drop.Id, out var item) => (item.Tier, (int)item.Rarity),
                EntityType.Cargo when CargoDesc.TryGet(drop.Id, out var cargo) => (cargo.Tier, (int)cargo.Rarity),
                _ => (int.MaxValue, int.MaxValue)
            };
        }

        private partial class InteractionPanel
        {
            [RequiresManagedContext]
            private Element RenderCreatureLoot(Interaction row, Element selector) => EntityDetailPanel.Create(
                title: Props.title,
                children: new Children
                {
                    selector,
                    string.IsNullOrWhiteSpace(row.Note) ? Element.Null : P.Create(className: "text-center", text: row.Note),
                    RecipeSection("Possible drops", CreateLinks(row.Outputs, row.OutputTab, row.Id))
                });
        }
    }
}