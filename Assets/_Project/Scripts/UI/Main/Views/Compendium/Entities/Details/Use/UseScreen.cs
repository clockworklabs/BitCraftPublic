using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class UseScreen : RishElement<UseScreenProps>
        {
            protected override Element Render()
            {
                var children = new Children();
                if (Props.entityType == EntityType.Item || Props.entityType == EntityType.Cargo || Props.entityType == EntityType.Placeable)
                {
                    children.Add(PlaceableMethods.Create(entityType: Props.entityType, entityId: Props.entityId,
                        entityNavigationAction: OnEntityNavigation));
                }

                switch (Props.entityType)
                {
                    case EntityType.Item:
                        children.Add(Sell.Create(entityType: Props.entityType, entityId: Props.entityId));
                        children.Add(Build.Create(entityType: Props.entityType, entityId: Props.entityId, entityNavigationAction: OnEntityNavigation));
                        children.Add(CreatePlantingLinks());
                        children.Add(ConvertInto.Create(entityType: Props.entityType, entityId: Props.entityId, entityNavigationAction: OnEntityNavigation));
                        children.Add(CraftInto.Create(entityType: Props.entityType, entityId: Props.entityId, entityNavigationAction: OnEntityNavigation));
                        break;
                    case EntityType.Cargo:
                        children.Add(Sell.Create(entityType: Props.entityType, entityId: Props.entityId));
                        children.Add(Build.Create(entityType: Props.entityType, entityId: Props.entityId, entityNavigationAction: OnEntityNavigation));
                        children.Add(CreatePlantingLinks());
                        children.Add(ConvertInto.Create(entityType: Props.entityType, entityId: Props.entityId, entityNavigationAction: OnEntityNavigation));
                        children.Add(CraftInto.Create(entityType: Props.entityType, entityId: Props.entityId, entityNavigationAction: OnEntityNavigation));
                        children.Add(ExtractInto.Create(entityType: Props.entityType, entityId: Props.entityId, entityNavigationAction: OnEntityNavigation));
                        break;
                    case EntityType.Resource:
                        children.Add(ExtractInto.Create(entityType: Props.entityType, entityId: Props.entityId, entityNavigationAction: OnEntityNavigation));
                        break;
                    case EntityType.Building:
                        children.Add(CreateBuildingCrafts());
                        break;
                    case EntityType.Creature:
                        children.Add(CreateCreatureDrops());
                        break;
                    case EntityType.Placeable:
                        break;
                    default:
                        return Element.Null;
                }

                return VStack.Create(
                    className: "mt-2",
                    children: children);
            }

            private void OnEntityNavigation(EntityType entityType, int entityId) => Props.entityNavigationAction?.Invoke(entityType, entityId);

            [RequiresManagedContext]
            private Element CreatePlantingLinks()
            {
                var resources = new Children();
                foreach (var recipe in ResourcePlacementRecipeDesc.Enumerator)
                {
                    if (!recipe.IsVisibleInCompendium()) continue;
                    if (!recipe.ConsumedItemStacks.Any(IsSelectedItem) && !recipe.ConsumedCargoStacks.Any(IsSelectedItem)) continue;
                    resources.Add(EntityConcept.Create(type: EntityType.Resource, id: recipe.ResourceDescriptionId, clickAction: OnEntityNavigation));
                }
                return resources.Count > 0
                    ? EntityDetailPanel.Create(title: "Plant", children: Grid.Create(gap: 1, children: resources))
                    : Element.Null;
            }

            private bool IsSelectedItem(InputItemStack stack) => stack.ItemId == Props.entityId && Props.entityType.IsEqualTo(stack.ItemType);

            [RequiresManagedContext]
            private Element CreateBuildingCrafts()
            {
                var building = BuildingDesc.Get(Props.entityId);
                var recipeIds = new RishList<int>();
                foreach (var recipe in CraftingRecipeDesc.Enumerator)
                {
                    if (!recipe.IsVisibleInCompendium()) continue;
                    var requirement = recipe.BuildingRequirement;
                    if (requirement != null && requirement.BuildingType != 0 && building.FulfillsFunction(requirement.BuildingType, requirement.Tier))
                    {
                        recipeIds.Add(recipe.Id);
                    }
                }
                return recipeIds.Count > 0
                    ? CraftContent.Create(entityType: Props.entityType, entityId: Props.entityId,
                        craftingRecipeIds: recipeIds, entityNavigationAction: OnEntityNavigation)
                    : Element.Null;
            }

            [RequiresManagedContext]
            private Element CreateCreatureDrops()
            {
                var drops = new Children();
                foreach (var drop in EnemyDesc.Get((EnemyType)Props.entityId).GetCompendiumDrops())
                {
                    drops.Add(EntityConcept.Create(
                        type: drop.type == ItemType.Item ? EntityType.Item : EntityType.Cargo,
                        id: drop.id,
                        showItemList: true,
                        clickAction: OnEntityNavigation));
                }
                return drops.Count > 0
                    ? EntityDetailPanel.Create(title: "Drops", children: Grid.Create(gap: 1, children: drops))
                    : Element.Null;
            }
        }

        [RishValueType]
        public struct UseScreenProps
        {
            public EntityType entityType;
            public int entityId;

            [IgnoreComparison]
            public Action<EntityType, int> entityNavigationAction;
        }
    }
}