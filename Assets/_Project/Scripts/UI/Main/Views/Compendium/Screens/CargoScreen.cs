using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class CargoScreen : RishElement<CargoScreenProps, CargoScreenState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.KnowledgeCargoState.OnUpdate += KnowledgeCargoState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.KnowledgeCargoState.OnUpdate -= KnowledgeCargoState_OnUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                if (Props.initialSelectedEntityId != 0 && !Discovery.DiscoveredCargo(Props.initialSelectedEntityId))
                {
                    SpacetimeService.conn.Reducers.DiscoverCargo(Props.initialSelectedEntityId);
                }

                LoadCargo();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                var cargoDesc = State.selectedEntity.HasValue ? CargoDesc.Get(State.selectedEntity.Value.id) : null;

                return HStack.Create(
                    className: "flex-grow-1",
                    gap: 3,
                    children: new Children
                    {
                        EntitySelector.Create(
                            initialSelectedEntityId: Props.initialSelectedEntityId,
                            acquiredCount: State.acquiredCount,
                            unacquiredCount: State.unacquiredCount,
                            entityType: EntityType.Cargo,
                            entitySize: EntitySize.Large,
                            entities: State.cargo,
                            entitySelectedAction: SetSelectedEntity),
                        cargoDesc != null
                            ? EntityDetails.Create(
                                key: (ulong)State.selectedEntity.Value.id,
                                type: EntityType.Cargo,
                                id: State.selectedEntity.Value.id,
                                acquired: State.selectedEntity.Value.acquired,
                                iconAddress: cargoDesc.IconAssetName,
                                tier: State.selectedEntity.Value.tier,
                                tag: cargoDesc.Tag,
                                name: State.selectedEntity.Value.name,
                                rarity: cargoDesc.Rarity,
                                initialTab: Props.initialSelectedEntityId == State.selectedEntity.Value.id ? Props.initialDetailTab : EntityDetailTab.Obtain,
                                initialInteractionId: Props.initialSelectedEntityId == State.selectedEntity.Value.id ? Props.initialInteractionId : 0,
                                entityNavigationAction: OnEntityNavigation)
                            : Element.Null
                    });
            }

            private void SetSelectedEntity(EntityInfo v) => SetSelectedEntity((EntityInfo?)v);

            private void LoadCargo()
            {

                using (ManagedContext.New())
                {
                    var cargo = new RishList<EntityInfo>();
                    var acquiredCount = 0;
                    var unacquiredCount = 0;

                    foreach (var knowledgeEntry in KnowledgeCargoState.Get(Player.LocalEntityId).Entries)
                    {
                        if (knowledgeEntry.State == KnowledgeState.Unknown || !CargoDesc.TryGet(knowledgeEntry.Id, out var cargoDesc)) continue;

                        cargo.Add(new EntityInfo
                        {
                            id = knowledgeEntry.Id,
                            name = cargoDesc.Name,
                            acquired = knowledgeEntry.State == KnowledgeState.Acquired,
                            tier = cargoDesc.Tier,
                            rarity = cargoDesc.Rarity
                        });

                        switch (knowledgeEntry.State)
                        {
                            case KnowledgeState.Acquired:
                                acquiredCount++;
                                break;
                            case KnowledgeState.Discovered:
                                unacquiredCount++;
                                break;
                        }
                    }

                    SetCargo(cargo);
                    SetAcquiredCount(acquiredCount);
                    SetUnacquiredCount(unacquiredCount);
                }
            }

            private void KnowledgeCargoState_OnUpdate(EventContext dbEvent, KnowledgeCargoState oldValue, KnowledgeCargoState newValue)
            {
                if (newValue.EntityId == Player.LocalEntityId)
                {
                    LoadCargo();
                }
            }

            private void OnEntityNavigation(EntityType entityType, int entityId, EntityDetailTab detailTab, int interactionId) =>
                Props.entityNavigationAction?.Invoke(entityType, entityId, detailTab, interactionId);
        }

        [RishValueType]
        public struct CargoScreenProps
        {
            public int initialSelectedEntityId;
            public EntityDetailTab initialDetailTab;
            public int initialInteractionId;

            [IgnoreComparison]
            public Action<EntityType, int, EntityDetailTab, int> entityNavigationAction;
        }

        [RishValueType]
        public struct CargoScreenState
        {
            public RishList<EntityInfo> cargo;
            public int acquiredCount;
            public int unacquiredCount;
            public EntityInfo? selectedEntity;
        }
    }
}