using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class CollectionScreen : RishElement<CollectionScreenProps, CollectionScreenState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.KnowledgeVaultState.OnUpdate += KnowledgeVaultState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.KnowledgeVaultState.OnUpdate -= KnowledgeVaultState_OnUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                LoadCollectibles();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                var collectibleDesc = State.selectedEntity.HasValue ? CollectibleDesc.Get(State.selectedEntity.Value.id) : null;

                return HStack.Create(
                    className: "flex-grow-1",
                    gap: 3,
                    children: new Children
                    {
                        EntitySelector.Create(
                            initialSelectedEntityId: Props.initialSelectedEntityId,
                            acquiredCount: State.collectibles.Count,
                            unacquiredCount: 0,
                            entityType: EntityType.Collectible,
                            entitySize: EntitySize.Medium,
                            entities: State.collectibles,
                            entitySelectedAction: SetSelectedEntity),
                        collectibleDesc != null
                            ? EntityDetails.Create(
                                key: (ulong)State.selectedEntity.Value.id,
                                type: EntityType.Collectible,
                                id: State.selectedEntity.Value.id,
                                acquired: State.selectedEntity.Value.acquired,
                                iconAddress: collectibleDesc.IconAssetName,
                                tier: State.selectedEntity.Value.tier,
                                tag: collectibleDesc.Tag,
                                name: State.selectedEntity.Value.name,
                                rarity: collectibleDesc.CollectibleRarity,
                                entityNavigationAction: OnEntityNavigation)
                            : Element.Null
                    });
            }

            private void SetSelectedEntity(EntityInfo v) => SetSelectedEntity((EntityInfo?)v);

            private void LoadCollectibles()
            {
                if (Props.initialSelectedEntityId != 0)
                {
                    SpacetimeService.conn.Reducers.DiscoverCollectible(Props.initialSelectedEntityId);
                }

                using (ManagedContext.New())
                {
                    var collectibles = new RishList<EntityInfo>();

                    foreach (var vaultCollectible in Player.Local.Vault.Collectibles)
                    {
                        var collectibleDesc = CollectibleDesc.Get(vaultCollectible.Id);
                        if (collectibleDesc == null)
                        {
                            continue;
                        }

                        collectibles.Add(new EntityInfo
                        {
                            id = vaultCollectible.Id,
                            name = collectibleDesc.Name,
                            acquired = true,
                            rarity = collectibleDesc.CollectibleRarity,
                        });
                    }

                    SetCollectibles(collectibles);
                }
            }

            private void KnowledgeVaultState_OnUpdate(EventContext dbEvent, KnowledgeVaultState oldValue, KnowledgeVaultState newValue)
            {
                if (newValue.EntityId == Player.LocalEntityId)
                {
                    LoadCollectibles();
                }
            }

            private void OnEntityNavigation(EntityType entityType, int entityId) => Props.entityNavigationAction?.Invoke(entityType, entityId);
        }

        [RishValueType]
        public struct CollectionScreenProps
        {
            public int initialSelectedEntityId;

            [IgnoreComparison]
            public Action<EntityType, int> entityNavigationAction;
        }

        [RishValueType]
        public struct CollectionScreenState
        {
            public RishList<EntityInfo> collectibles;
            public EntityInfo? selectedEntity;
        }
    }
}