using System;
using System.Collections.Generic;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public static class CompendiumModalExtensions
    {
        private static readonly HashSet<byte> HiddenBiomes = new()
        {
            (byte)Biome.Dev,
            (byte)Biome.Cave,
            (byte)Biome.TropicalCanopy,
            (byte)Biome.DesertedBeach,
            (byte)Biome.VolcanicCrag,
            (byte)Biome.UnchartedOcean
        };

        public static bool IsVisibleInCompendium(this BiomeDesc biome) =>
            biome != null && !HiddenBiomes.Contains(biome.BiomeType);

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

        public static bool IsVisibleInCompendium(this PlaceablePlacementDesc recipe) =>
            IsRecipeVisible(false, recipe.RequiredKnowledges);

        public static bool IsVisibleInCompendium(this PlaceableInteractionDesc recipe) =>
            IsRecipeVisible(false, recipe.RequiredKnowledges);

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