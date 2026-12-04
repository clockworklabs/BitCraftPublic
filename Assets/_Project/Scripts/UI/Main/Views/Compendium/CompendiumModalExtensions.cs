using System;
using System.Collections.Generic;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public static class CompendiumModalExtensions
    {
        public static string GetIcon(this CompendiumModal.Tab tab) => tab switch
        {
            CompendiumModal.Tab.Items => SimplifiedIcons.Items,
            CompendiumModal.Tab.Cargo => SimplifiedIcons.Cargo,
            CompendiumModal.Tab.Creatures => SimplifiedIcons.Creatures,
            CompendiumModal.Tab.Resources => SimplifiedIcons.Resources,
            CompendiumModal.Tab.Structures => SimplifiedIcons.Buildings,
            CompendiumModal.Tab.Collection => SimplifiedIcons.Vault,
            CompendiumModal.Tab.Progression => SimplifiedIcons.Professions,
            // CompendiumModal.Tab.Geography => SimplifiedIcons.Geography,
            CompendiumModal.Tab.Knowledge => SimplifiedIcons.Knowledge,
            CompendiumModal.Tab.Placeables => BasicIcons.Drop,
            CompendiumModal.Tab.Biomes => SimplifiedIcons.Geography,
            // CompendiumModal.Tab.Guides => SimplifiedIcons.Tutorials,
            _ => throw new ArgumentOutOfRangeException(nameof(tab), tab, null)
        };

        public static string GetTitle(this CompendiumModal.Tab tab) => tab switch
        {
            CompendiumModal.Tab.Items => "Items",
            CompendiumModal.Tab.Cargo => "Cargo",
            CompendiumModal.Tab.Creatures => "Creatures",
            CompendiumModal.Tab.Resources => "Resources",
            CompendiumModal.Tab.Structures => "Structures",
            CompendiumModal.Tab.Collection => "Collection",
            CompendiumModal.Tab.Progression => "Progression",
            // CompendiumModal.Tab.Geography => "Geography",
            CompendiumModal.Tab.Knowledge => "Knowledge",
            CompendiumModal.Tab.Placeables => "Placeables",
            CompendiumModal.Tab.Biomes => "Biomes",
            // CompendiumModal.Tab.Guides => "Guides",
            _ => throw new ArgumentOutOfRangeException(nameof(tab), tab, null)
        };

        public static string GetTitle(this CompendiumModal.EntityDetailTab tab) => tab switch
        {
            CompendiumModal.EntityDetailTab.Info => "Info",
            CompendiumModal.EntityDetailTab.Obtain => "Obtain",
            CompendiumModal.EntityDetailTab.Use => "Use",
            _ => throw new ArgumentOutOfRangeException(nameof(tab), tab, null)
        };

        public static string GetText(this CompendiumModal.StateFilter stateFilter) => stateFilter switch
        {
            CompendiumModal.StateFilter.None => "No Filter",
            CompendiumModal.StateFilter.Acquired => "Acquired",
            CompendiumModal.StateFilter.Unacquired => "Unacquired",
            _ => throw new ArgumentOutOfRangeException(nameof(stateFilter), stateFilter, null)
        };

        public static bool IsEqualTo(this CompendiumModal.EntityType entityType, ItemType itemType) => entityType switch
        {
            CompendiumModal.EntityType.Item => itemType == ItemType.Item,
            CompendiumModal.EntityType.Cargo => itemType == ItemType.Cargo,
            _ => false
        };

        public static bool ContainsEntity(this ItemStack stack, CompendiumModal.EntityType type, int id)
        {
            if (stack.ItemId == id && type.IsEqualTo(stack.ItemType)) return true;
            if (stack.ItemType != ItemType.Item || !ItemDesc.TryGet(stack.ItemId, out var item) ||
                item.ItemListId == 0 || !ItemListDesc.TryReduceList(item.ItemListId, false, out var outputs)) return false;

            foreach (var output in outputs)
            {
                if (output.id == id && type.IsEqualTo(output.type)) return true;
            }
            return false;
        }

        // Match the server's discovery prerequisites: every required knowledge must be acquired.
        public static bool IsRecipeVisible(bool discovered, IEnumerable<int> requiredKnowledges)
        {
            if (discovered) return true;
            foreach (var id in requiredKnowledges)
            {
                if (!Discovery.AcquiredSecondaryKnowledge(id)) return false;
            }
            return true;
        }

        public static bool IsVisibleInCompendium(this CraftingRecipeDesc recipe) =>
            IsRecipeVisible(Discovery.DiscoveredCrafting(recipe.Id), recipe.RequiredKnowledges);

        public static bool IsVisibleInCompendium(this ExtractionRecipeDesc recipe) =>
            IsRecipeVisible(Discovery.DiscoveredExtraction(recipe.Id), recipe.RequiredKnowledges);

        public static bool IsVisibleInCompendium(this ConstructionRecipeDesc recipe) =>
            IsRecipeVisible(Discovery.DiscoveredConstruction(recipe.Id), recipe.RequiredKnowledges);

        public static bool IsVisibleInCompendium(this ResourcePlacementRecipeDesc recipe) =>
            IsRecipeVisible(Discovery.DiscoveredResourcePlacement(recipe.Id), recipe.RequiredKnowledges);

        public static bool IsVisibleInCompendium(this PlaceablePlacementDesc recipe) =>
            IsRecipeVisible(false, recipe.RequiredKnowledges);

        public static bool IsVisibleInCompendium(this PlaceableInteractionDesc recipe) =>
            IsRecipeVisible(false, recipe.RequiredKnowledges);

        public static IEnumerable<(ItemType type, int id)> GetCompendiumDrops(this EnemyDesc enemy)
        {
            var drops = new HashSet<(ItemType type, int id)>();
            foreach (var entry in enemy.ExtractedItemStacks)
            {
                var stack = entry.ItemStack;
                if (stack == null) continue;
                if (stack.ItemType == ItemType.Item && ItemDesc.TryGet(stack.ItemId, out var item) && item.ItemListId != 0)
                {
                    AddCompendiumLootList(drops, item.ItemListId);
                }
                else
                {
                    drops.Add((stack.ItemType, stack.ItemId));
                }
            }
            foreach (var contribution in SpacetimeService.conn.Db.ContributionLootDesc.EnemyTypeId.Filter(enemy.EnemyType))
            {
                AddCompendiumLootList(drops, contribution.ItemListId);
            }
            return drops;
        }

        private static void AddCompendiumLootList(HashSet<(ItemType type, int id)> drops, int itemListId)
        {
            if (!ItemListDesc.TryReduceList(itemListId, false, out var outputs)) return;
            foreach (var output in outputs) drops.Add((output.type, output.id));
        }

        public static KnowledgeState GetKnowledgeState(this List<KnowledgeEntry> knowledgeEntries, int id)
        {
            foreach (var knowledgeEntry in knowledgeEntries)
            {
                if (knowledgeEntry.Id == id)
                {
                    return knowledgeEntry.State;
                }
            }

            return KnowledgeState.Unknown;
        }
    }
}