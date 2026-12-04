using System;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class ObtainScreen : RishElement<ObtainScreenProps>
        {
            protected override Element Render()
            {
                var children = new Children();
                if (Props.entityType == EntityType.Cargo || Props.entityType == EntityType.Placeable)
                {
                    children.Add(PlaceableMethods.Create(entityType: Props.entityType, entityId: Props.entityId,
                        obtaining: true, entityNavigationAction: OnEntityNavigation));
                }

                switch (Props.entityType)
                {
                    case EntityType.Item:
                        children.Add(ConvertFrom.Create(entityType: Props.entityType, entityId: Props.entityId, entityNavigationAction: OnEntityNavigation));
                        children.Add(CraftFrom.Create(entityType: Props.entityType, entityId: Props.entityId, entityNavigationAction: OnEntityNavigation));
                        children.Add(Find.Create(entityId: Props.entityId));
                        children.Add(Buy.Create(entityType: Props.entityType, entityId: Props.entityId));
                        children.Add(Dropped.Create(entityType: Props.entityType, entityId: Props.entityId, entityNavigationAction: OnEntityNavigation));
                        children.Add(ExtractFrom.Create(entityType: Props.entityType, entityId: Props.entityId, entityNavigationAction: OnEntityNavigation));
                        children.Add(PlaceableMethods.Create(entityType: Props.entityType, entityId: Props.entityId,
                            obtaining: true, entityNavigationAction: OnEntityNavigation));
                        break;
                    case EntityType.Building:
                        foreach (var recipe in ConstructionRecipeDesc.Enumerator)
                        {
                            if (recipe.BuildingDescriptionId != Props.entityId || !recipe.IsVisibleInCompendium()) continue;
                            children.Add(EntityDetailPanel.Create(
                                title: "Build",
                                children: EntityConstructionList.Create(
                                    recipeId: recipe.Id,
                                    selectable: true,
                                    action: OnItemClicked)));
                        }
                        break;
                    case EntityType.Resource:
                        foreach (var recipe in ResourcePlacementRecipeDesc.Enumerator)
                        {
                            if (recipe.ResourceDescriptionId != Props.entityId || !recipe.IsVisibleInCompendium()) continue;
                            children.Add(EntityDetailPanel.Create(
                                title: "Plant",
                                children: EntityResourcePlacementList.Create(
                                    recipeId: recipe.Id,
                                    selectable: true,
                                    action: OnItemClicked)));
                        }
                        break;
                    case EntityType.Cargo:
                        children.Add(Buy.Create(entityType: Props.entityType, entityId: Props.entityId));
                        children.Add(Dropped.Create(entityType: Props.entityType, entityId: Props.entityId, entityNavigationAction: OnEntityNavigation));
                        children.Add(ConvertFrom.Create(entityType: Props.entityType, entityId: Props.entityId, entityNavigationAction: OnEntityNavigation));
                        children.Add(CraftFrom.Create(entityType: Props.entityType, entityId: Props.entityId, entityNavigationAction: OnEntityNavigation));
                        children.Add(ExtractFrom.Create(entityType: Props.entityType, entityId: Props.entityId, entityNavigationAction: OnEntityNavigation));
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

            private void OnItemClicked(ItemType type, int id) => OnEntityNavigation(type == ItemType.Item ? EntityType.Item : EntityType.Cargo, id);
        }

        [RishValueType]
        public struct ObtainScreenProps
        {
            public EntityType entityType;
            public int entityId;

            [IgnoreComparison]
            public Action<EntityType, int> entityNavigationAction;
        }
    }
}