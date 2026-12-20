using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class PlaceablesScreen : RishElement<PlaceablesScreenProps, PlaceablesScreenState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                using (ManagedContext.New())
                {
                    var placeables = new RishList<EntityInfo>();
                    foreach (var placeable in SpacetimeService.conn.Db.PlaceableDesc.Iter())
                    {
                        placeables.Add(new EntityInfo
                        {
                            id = placeable.Id,
                            name = placeable.Name,
                            tier = placeable.Tier,
                            rarity = placeable.Rarity
                        });
                    }
                    SetPlaceables(placeables);
                }
            }

            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                var selected = State.selectedEntity;
                var placeable = selected.HasValue ? SpacetimeService.conn.Db.PlaceableDesc.Id.Find(selected.Value.id) : null;
                return HStack.Create(
                    className: "flex-grow-1",
                    gap: 3,
                    children: new Children
                    {
                        EntitySelector.Create(
                            initialSelectedEntityId: Props.initialSelectedEntityId,
                            entityType: EntityType.Placeable,
                            entitySize: EntitySize.Medium,
                            entities: State.placeables,
                            entitySelectedAction: OnEntitySelected),
                        placeable != null
                            ? EntityDetails.Create(
                                key: (ulong)placeable.Id,
                                type: EntityType.Placeable,
                                id: placeable.Id,
                                iconAddress: placeable.IconAssetName,
                                tier: placeable.Tier,
                                tag: placeable.Tag,
                                name: placeable.Name,
                                rarity: placeable.Rarity,
                                initialTab: Props.initialSelectedEntityId == selected.Value.id ? Props.initialDetailTab : EntityDetailTab.Obtain,
                                initialInteractionId: Props.initialSelectedEntityId == selected.Value.id ? Props.initialInteractionId : 0,
                                entityNavigationAction: OnEntityNavigation)
                            : Element.Null
                    });
            }

            private void OnEntitySelected(EntityInfo entity) => SetSelectedEntity((EntityInfo?)entity);
            private void OnEntityNavigation(EntityType entityType, int entityId, EntityDetailTab detailTab, int interactionId) =>
                Props.entityNavigationAction?.Invoke(entityType, entityId, detailTab, interactionId);
        }

        [RishValueType]
        public struct PlaceablesScreenProps
        {
            public int initialSelectedEntityId;
            public EntityDetailTab initialDetailTab;
            public int initialInteractionId;
            [IgnoreComparison]
            public Action<EntityType, int, EntityDetailTab, int> entityNavigationAction;
        }

        [RishValueType]
        public struct PlaceablesScreenState
        {
            public RishList<EntityInfo> placeables;
            public EntityInfo? selectedEntity;
        }
    }
}