using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private sealed partial class InteractionIndex
        {
            private IEnumerable<object> AddQuestDropPanels(Dictionary<int, HashSet<RelatedEntity>> sourcesByList)
            {
                var db = connection.Db;
                if (db.QuestDropDesc.Count > 0)
                {
                    foreach (var recipe in CraftingRecipeDesc.Enumerator)
                    {
                        yield return null;
                        IndexLootSources(sourcesByList, recipe.CraftedItemStacks, Inputs(recipe.ConsumedItemStacks));
                    }
                    foreach (var recipe in ExtractionRecipeDesc.Enumerator.Where(recipe => recipe.ResourceId > 0))
                    {
                        yield return null;
                        IndexLootSources(sourcesByList, recipe.ExtractedItemStacks.Where(roll => roll.Probability > 0).Select(roll => roll.ItemStack),
                            One(Resource(recipe.ResourceId)));
                    }
                }

                foreach (var drop in db.QuestDropDesc.Iter())
                {
                    yield return null;
                    var sources = new List<RelatedEntity>();
                    if (drop.EnemyId > 0) sources.Add(Creature(drop.EnemyId));
                    if (drop.ItemListId > 0 && sourcesByList.TryGetValue(drop.ItemListId, out var lootSources))
                        sources.AddRange(lootSources);
                    if (drop.ExtractionId > 0 && db.ExtractionRecipeDesc.Id.Find(drop.ExtractionId) is { } recipe)
                    {
                        if (recipe.ResourceId > 0)
                        {
                            sources.Add(Resource(recipe.ResourceId));
                            sources.AddRange(Inputs(recipe.ConsumedItemStacks));
                        }
                        else if (sources.Count == 0)
                        {
                            continue;
                        }
                    }
                    Add("Quest drop", sources, Rolled(new[] { drop.ItemDrop }),
                        label: db.QuestChainDesc.Id.Find(drop.RequiredQuestId)?.Name,
                        restrictions: new[] { drop.RequiredStageId == 0 ? "During the quest" : "During the relevant quest stage" },
                        visible: () => CanSeeQuest(drop.RequiredQuestId), order: 45);
                }
            }

            private static void IndexLootSources(Dictionary<int, HashSet<RelatedEntity>> sourcesByList,
                IEnumerable<ItemStack> stacks, IEnumerable<RelatedEntity> sources)
            {
                foreach (var stack in stacks)
                    if (stack is { ItemType: ItemType.Item } && ItemDesc.TryGet(stack.ItemId, out var item) && item.ItemListId > 0)
                        IndexLootList(sourcesByList, item.ItemListId, sources.ToArray());
            }

            private static void IndexLootList(Dictionary<int, HashSet<RelatedEntity>> sourcesByList, int listId, RelatedEntity[] sources)
            {
                var pending = new Stack<int>();
                var visited = new HashSet<int>();
                pending.Push(listId);
                while (pending.Count > 0)
                {
                    var current = pending.Pop();
                    if (!visited.Add(current) || !ItemListDesc.TryGet(current, out var list)) continue;
                    if (!sourcesByList.TryGetValue(current, out var knownSources))
                    {
                        knownSources = new HashSet<RelatedEntity>();
                        sourcesByList.Add(current, knownSources);
                    }
                    knownSources.UnionWith(sources);
                    foreach (var stack in list.Possibilities.Where(possibility => possibility.Probability > 0).SelectMany(possibility => possibility.Items))
                        if (stack is { ItemType: ItemType.Item } && ItemDesc.TryGet(stack.ItemId, out var item) && item.ItemListId > 0)
                            pending.Push(item.ItemListId);
                }
            }
        }
    }
}