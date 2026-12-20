using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class InteractionPanel : RishElement<InteractionPanelProps, InteractionPanelState>
        {
            protected override Element Render()
            {
                var interactionIndex = InteractionIndex.Current;
                if (interactionIndex == null) return Element.Null;
                var rows = interactionIndex.Get(Props.entityType, Props.entityId, Props.tab)
                    .Where(row => row.Title == Props.title.ToString() && row.Order == Props.order).ToArray();
                if (rows.Length == 0) return Element.Null;

                switch (rows[0].Title)
                {
                    case LockedCollectibleTitle:
                    case UnavailablePremiumShopTitle:
                        return EntityDetailPanel.Create(title: Props.title);
                    case AchievementPanelTitle when Props.entityType == EntityType.Collectible && Props.tab == EntityDetailTab.Obtain:
                        return RenderAchievementRewards(rows);
                    case FindOnMapTitle:
                        return RenderFindOnMap();
                    case FoundInPanelTitle when Props.entityType == EntityType.Biome && Props.tab == EntityDetailTab.Use:
                        return RenderBiomeContents(rows);
                    case StorePanelTitle when Props.entityType == EntityType.Building:
                        return RenderStore(rows[0]);
                }

                var initial = Array.FindIndex(rows, row => row.Id == Props.initialInteractionId);
                var index = State.selectedIndex > 0 ? Math.Min(State.selectedIndex - 1, rows.Length - 1) : Math.Max(0, initial);
                if (rows.Length == 1) return RenderRow(rows[index], Element.Null);

                var options = new RishList<DropdownOption>();
                foreach (var row in rows)
                {
                    var related = (Props.tab == EntityDetailTab.Obtain ? row.Inputs : row.Outputs)
                        .Where(entity => entity.Type != Props.entityType || entity.Id != Props.entityId);
                    var label = row.DisplayLabel ?? string.Join(", ", related.Take(2).Select(EntityName).Where(name => !string.IsNullOrEmpty(name)));
                    options.Add(string.IsNullOrWhiteSpace(label) ? $"{{0}} ({{1}})|~{Props.title}|~{options.Count + 1}" : label);
                }

                return RenderRow(rows[index], Dropdown.Create(options: options, index: index, action: index => SetSelectedIndex(index + 1)));
            }

            [RequiresManagedContext]
            private Element RenderRow(Interaction row, Element selector)
            {
                if (row.RecipeRequirements != null) return RenderRecipe(row, selector);

                if (Props.entityType == EntityType.Creature && row.Title is "Hunt" or "Loot")
                    return RenderCreatureLoot(row, selector);

                var inputs = CreateLinks(row.Inputs, EntityDetailTab.Use, row.Id);
                var requirements = CreateLinks(row.Requirements, EntityDetailTab.Use, row.Id);
                var showSourcesOnly = Props.tab == EntityDetailTab.Obtain
                    && row.Title is FoundInPanelTitle or "Found inside" or "Attracts creatures";
                if (showSourcesOnly && inputs.Count + requirements.Count == 0 && string.IsNullOrWhiteSpace(row.Label))
                    return Element.Null;

                var title = Props.title;
                if (showSourcesOnly && row.Title == "Attracts creatures") title = "Attracted by";
                var outputs = showSourcesOnly
                    ? new Children()
                    : CreateLinks(row.Outputs, row.OutputTab, row.Id);
                var outputHeading = row.OutputHeading;
                var additionalSections = new Children();
                foreach (var group in row.AdditionalOutputs.GroupBy(output => output.Label))
                {
                    var links = CreateLinks(group.Select(output => output.Entity), row.OutputTab, row.Id);
                    if (outputs.Count == 0)
                    {
                        outputs = links;
                        outputHeading = group.Key;
                    }
                    else
                        additionalSections.Add(RecipeSection(group.Key, links));
                }

                var requirementText = new Children();
                foreach (var restriction in row.Restrictions)
                    requirementText.Add(P.Create(className: "text-center", text: restriction));

                return EntityDetailPanel.Create(
                    title: title,
                    children: new Children
                    {
                        selector,
                        string.IsNullOrWhiteSpace(row.Label) || selector.IsValid
                            ? Element.Null : P.Create(className: "text-center", text: row.Label),
                        requirements.Count == 0 ? Element.Null : Grid.Create(gap: 1, children: requirements),
                        requirementText.Count == 0 ? Element.Null : VStack.Create(gap: 2, children: requirementText),
                        string.IsNullOrWhiteSpace(row.Note)
                            ? Element.Null : P.Create(className: "text-center", text: row.Note),
                        outputHeading == null || outputs.Count == 0
                            ? Element.Null : H6.Create(className: "text-center", text: outputHeading),
                        CreateInteractionLayout(inputs, outputs),
                        additionalSections
                    });
            }

            [RequiresManagedContext]
            private Children AdditionalOutputSections(Interaction row)
            {
                var sections = new Children();
                foreach (var group in row.AdditionalOutputs.GroupBy(output => output.Label))
                    sections.Add(RecipeSection(group.Key, CreateLinks(group.Select(output => output.Entity), row.OutputTab, row.Id)));
                return sections;
            }

            [RequiresManagedContext]
            private Children CreateLinks(IEnumerable<RelatedEntity> entities, EntityDetailTab tab, int interactionId)
            {
                var result = new Children();
                foreach (var entity in entities)
                {
                    if (entity.AllowHiddenReference && entity.Type == EntityType.Item && ItemDesc.TryGet(entity.Id, out var item))
                    {
                        result.Add(ItemTooltip.Create(id: entity.Id, hideButtons: true, hideOpenInCompendium: true,
                            content: BitCraft.UI.Randy.EntityFrame.Create(
                                size: BitCraft.UI.Randy.EntityFrame.Size.Small,
                                tier: item.Tier, rarity: item.Rarity, iconSpriteAddress: ItemDesc.IconAssetNameParsed(item.Id, 1))));
                        continue;
                    }

                    if (entity.AllowHiddenReference && entity.Type == EntityType.Resource
                        && ResourceDesc.TryGet(entity.Id, out var resource) && !resource.CompendiumEntry)
                    {
                        result.Add(ResourceTooltip.Create(id: entity.Id, hideButtons: true, hideOpenInCompendium: true,
                            content: BitCraft.UI.Randy.EntityFrame.Create(
                                size: BitCraft.UI.Randy.EntityFrame.Size.Medium,
                                tier: resource.Tier, rarity: resource.Rarity, iconSpriteAddress: resource.IconAssetName)));
                        continue;
                    }

                    if (entity.AllowHiddenReference && entity.Type == EntityType.Building
                        && BuildingDesc.TryGet(entity.Id, out var entrance) && !entrance.ShowInCompendium)
                    {
                        result.Add(BuildingConcept.Create(id: entity.Id, selectable: false,
                            hideButtonsInTooltip: true, hideOpenInCompendiumInTooltip: true));
                        continue;
                    }

                    void Navigate(EntityType type, int id) => Props.navigate?.Invoke(type, id, tab, interactionId);
                    var isSelected = entity.Type == Props.entityType && entity.Id == Props.entityId;
                    Action<EntityType, int> click = isSelected ? null : Navigate;
                    if (!entity.Quantity.IsZero && (entity.Type == EntityType.Item || entity.Type == EntityType.Cargo))
                        result.Add(EntityInstance.Create(type: entity.Type, id: entity.Id, quantity: entity.Quantity,
                            selectable: !isSelected, clickAction: click));
                    else
                        result.Add(EntityConcept.Create(type: entity.Type, id: entity.Id, showItemList: true, clickAction: click));
                }
                return result;
            }

            private static string EntityName(RelatedEntity entity) => entity.Type switch
            {
                EntityType.Item => ItemDesc.TryGet(entity.Id, out var item) ? item.Name : null,
                EntityType.Cargo => CargoDesc.TryGet(entity.Id, out var cargo) ? cargo.Name : null,
                EntityType.Creature => SpacetimeService.conn.Db.EnemyDesc.EnemyType.Find(entity.Id)?.Name,
                EntityType.Resource => ResourceDesc.TryGet(entity.Id, out var resource) ? resource.Name : null,
                EntityType.Building => BuildingDesc.TryGet(entity.Id, out var building) ? building.Name : null,
                EntityType.Collectible => CollectibleDesc.TryGet(entity.Id, out var collectible) ? collectible.Name : null,
                EntityType.Placeable => SpacetimeService.conn.Db.PlaceableDesc.Id.Find(entity.Id)?.Name,
                EntityType.Biome => SpacetimeService.conn.Db.BiomeDesc.BiomeType.Find((byte)entity.Id)?.Name,
                _ => null
            };
        }

        [RishValueType]
        public struct InteractionPanelProps
        {
            public RishString title;
            public int rowCount;
            public EntityType entityType;
            public int entityId;
            public EntityDetailTab tab;
            public int order;
            public int initialInteractionId;
            [IgnoreComparison]
            public Action<EntityType, int, EntityDetailTab, int> navigate;
        }

        [RishValueType]
        public struct InteractionPanelState
        {
            public int selectedIndex;
        }

        [RequiresManagedContext]
        private static Element CreateInteractionLayout(Children inputs, Children outputs)
        {
            if (inputs.Count == 0 && outputs.Count == 0) return Element.Null;
            if (inputs.Count == 0) return Grid.Create(gap: 1, children: outputs);
            if (outputs.Count == 0) return Grid.Create(gap: 1, children: inputs);

            return HStack.Create(
                className: "align-items-start",
                gap: 3,
                children: new Children
                {
                    VStack.Create(className: new ClassName { "flex-grow-1", "flex-basis-0" },
                        children: Grid.Create(gap: 1, children: inputs)),
                    Icon.Create(className: "align-self-center", size: 3, symbol: BasicIcons.ArrowRight),
                    VStack.Create(className: new ClassName { "flex-grow-1", "flex-basis-0" },
                        children: Grid.Create(gap: 1, children: outputs))
                });
        }
    }
}