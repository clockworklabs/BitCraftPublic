using System;
using System.Linq;
using BitCraft.Internationalization;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        public static event Action<int, EntityType> OnEntitySelected;

        private partial class EntitySelector : RishElement<EntitySelectorProps, EntitySelectorState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                if (Props.initialSelectedEntityId != 0)
                {
                    SetEntityFiltering(default);
                    SetFilteredEntities(Props.entities);
                    SetSelectedEntityId(Props.initialSelectedEntityId);
                    return;
                }

                FilterEntities();
            }

            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                var entities = new Children();

                foreach (var entityInfo in State.filteredEntities)
                {
                    entities.Add(EntityConcept.Create(
                        type: Props.entityType,
                        id: entityInfo.id,
                        selected: entityInfo.id == State.selectedEntityId,
                        clickAction: OnEntityClicked
                    ));
                }

                return ComplexContainer.Create(
                    className: "compendium-selector",
                    content: VStack.Create(
                        className: "p-5",
                        gap: 3,
                        children: new Children
                        {
                            Props.entityType != EntityType.Placeable ? EntityStats.Create(
                                acquiredCount: Props.acquiredCount,
                                unacquiredCount: Props.unacquiredCount) : Element.Null,
                            EntityFiltering.Create(
                                hideStateFilter: Props.entityType == EntityType.Placeable,
                                nameFilter: State.entityFiltering.nameFilter,
                                stateFilter: State.entityFiltering.stateFilter,
                                tierFilter: State.entityFiltering.tierFilter,
                                stateChangedAction: SetFiltering),
                            EntitiesScrollView.Create(
                                className: "compendium-entities-grid",
                                gap: 1,
                                small: Props.entitySize == EntitySize.Small ? entities : Element.Null,
                                smallPerRow: 6,
                                medium: Props.entitySize == EntitySize.Medium ? entities : Element.Null,
                                mediumPerRow: 4,
                                large: Props.entitySize == EntitySize.Large ? entities : Element.Null,
                                largePerRow: 3),
                        }),
                    borderDetails: RTLDetails.Simple());
            }

            private void SetFiltering(EntityFilteringState value)
            {
                SetEntityFiltering(value);

                FilterEntities();
            }

            private void SetSelectedEntityId(int value)
            {
                RishSetSelectedEntityId(value);

                foreach (var filteredEntity in State.filteredEntities)
                {
                    if (filteredEntity.id != value)
                    {
                        continue;
                    }

                    Props.entitySelectedAction?.Invoke(filteredEntity);
                    break;
                }

                OnEntitySelected?.Invoke(value, Props.entityType);
            }

            private void SetFilteredEntities(RishList<EntityInfo> entities)
            {
                using (ManagedContext.New())
                {
                    var sortedEntities = new RishList<EntityInfo>();
                    foreach (var entity in entities.OrderBy(entity => entity.tier.v).ThenBy(entity => entity.rarity.v))
                    {
                        sortedEntities.Add(entity);
                    }
                    RishSetFilteredEntities(sortedEntities);
                }
            }

            private void FilterEntities()
            {
                if (RishUtils.SmartCompare(State.entityFiltering, default))
                {
                    SetFilteredEntities(Props.entities);
                    return;
                }

                using (ManagedContext.New())
                {
                    var filteredEntities = new RishList<EntityInfo>();

                    foreach (var entityInfo in Props.entities)
                    {
                        if (State.entityFiltering.stateFilter == StateFilter.Acquired && !entityInfo.acquired ||
                            (State.entityFiltering.stateFilter == StateFilter.Unacquired && entityInfo.acquired))
                        {
                            continue;
                        }

                        if (State.entityFiltering.tierFilter > 0 &&
                            entityInfo.tier != State.entityFiltering.tierFilter)
                        {
                            continue;
                        }

                        if (!LocalizedSearch.Matches(entityInfo.name, State.entityFiltering.nameFilter))
                        {
                            continue;
                        }

                        filteredEntities.Add(entityInfo);
                    }

                    SetFilteredEntities(filteredEntities);
                }
            }

            private void OnEntityClicked(EntityType entityType, int entityId) => SetSelectedEntityId(entityId);
        }

        [RishValueType]
        public struct EntitySelectorProps
        {
            public int initialSelectedEntityId;
            public int acquiredCount;
            public int unacquiredCount;
            public EntityType entityType;
            public EntitySize entitySize;
            public RishList<EntityInfo> entities;

            [IgnoreComparison]
            public Action<EntityInfo> entitySelectedAction;
        }

        [RishValueType]
        public struct EntitySelectorState
        {
            public EntityFilteringState entityFiltering;
            public RishList<EntityInfo> filteredEntities;
            public int selectedEntityId;
        }
    }
}