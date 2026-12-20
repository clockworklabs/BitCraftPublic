using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class CreaturesScreen : RishElement<CreaturesScreenProps, CreaturesScreenState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.KnowledgeEnemyState.OnUpdate += KnowledgeEnemyState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.KnowledgeEnemyState.OnUpdate -= KnowledgeEnemyState_OnUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                if (Props.initialSelectedEntityId != 0 && !Discovery.DiscoveredEnemy((EnemyType)Props.initialSelectedEntityId))
                {
                    SpacetimeService.conn.Reducers.DiscoverEnemy(Props.initialSelectedEntityId);
                }

                LoadCreatures();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                var enemyDesc = State.selectedEntity.HasValue ? EnemyDesc.Get((EnemyType)State.selectedEntity.Value.id) : null;

                return HStack.Create(
                    className: "flex-grow-1",
                    gap: 3,
                    children: new Children
                    {
                        EntitySelector.Create(
                            initialSelectedEntityId: Props.initialSelectedEntityId,
                            acquiredCount: State.acquiredCount,
                            unacquiredCount: State.unacquiredCount,
                            entityType: EntityType.Creature,
                            entitySize: EntitySize.Medium,
                            entities: State.creatures,
                            entitySelectedAction: SetSelectedEntity),
                        VStack.Create(
                            className: "flex-grow-1",
                            children: new Children
                            {
#if !BITCRAFT_PRODUCTION
                                (CheatModes.IsGameMaster && CheatModes.PlaceFromCompendium && CheatModes.TargetFloat.HasValue && enemyDesc != null)
                                    ? SmallButton.Create(
                                        type: SmallButton.Type.Primary,
                                        label: "[GM] Place",
                                        className: new ClassName
                                        {
                                            "top-0",
                                            "w-100",
                                            "m-2",
                                        },
                                        action: OnGameMasterButton
                                    ) : Element.Null,
#endif
                            enemyDesc != null
                                ? EntityDetails.Create(
                                    key: (ulong)State.selectedEntity.Value.id,
                                    type: EntityType.Creature,
                                    id: State.selectedEntity.Value.id,
                                    acquired: State.selectedEntity.Value.acquired,
                                    iconAddress: enemyDesc.IconAddress,
                                    tier: State.selectedEntity.Value.tier,
                                    tag: enemyDesc.Tag,
                                    name: State.selectedEntity.Value.name,
                                    rarity: enemyDesc.Rarity,
                                    initialTab: Props.initialSelectedEntityId == State.selectedEntity.Value.id ? Props.initialDetailTab : EntityDetailTab.Obtain,
                                    initialInteractionId: Props.initialSelectedEntityId == State.selectedEntity.Value.id ? Props.initialInteractionId : 0,
                                    entityNavigationAction: OnEntityNavigation)
                                : Element.Null
                        })
                    });
            }

            private void SetSelectedEntity(EntityInfo v) => SetSelectedEntity((EntityInfo?)v);

#if !BITCRAFT_PRODUCTION
            private void OnGameMasterButton()
            {
                if (!CheatModes.TargetFloat.HasValue)
                {
                    Log.Error($"CompendiumResourcesContent.OnGameMasterButton(): CheatModes.TargetFloat.HasValue is false. This should have been set from PlayerActionController.AddCheatActions(). Not performing the requested GM Action!");
                    return;
                }

                EnemyType enemyType = (EnemyType)State.selectedEntity.Value.id;

                // Send request
                FloatHexTile targetFloat = CheatModes.TargetFloat.Value;

                RequestManager.Shared.CheatPlaceCompendiumEnemy((SmallHexTile)targetFloat, enemyType);

                // Clean up ... Similar to: UniqueModal.CloseWindow()
                UIState.Close(ModalType.Compendium);
            }
#endif

            private void LoadCreatures()
            {

                using (ManagedContext.New())
                {
                    var creatures = new RishList<EntityInfo>();
                    var acquiredCount = 0;
                    var unacquiredCount = 0;

                    foreach (var knowledgeEntry in KnowledgeEnemyState.Get(Player.LocalEntityId).Entries)
                    {
                        var enemyDesc = EnemyDesc.Get((EnemyType)knowledgeEntry.Id);
                        if (knowledgeEntry.State == KnowledgeState.Unknown || enemyDesc == null)
                        {
                            continue;
                        }

                        creatures.Add(new EntityInfo
                        {
                            id = knowledgeEntry.Id,
                            name = enemyDesc.Name,
                            acquired = knowledgeEntry.State == KnowledgeState.Acquired,
                            tier = enemyDesc.Tier,
                            rarity = enemyDesc.Rarity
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

                    SetCreatures(creatures);
                    SetAcquiredCount(acquiredCount);
                    SetUnacquiredCount(unacquiredCount);
                }
            }

            private void KnowledgeEnemyState_OnUpdate(EventContext dbEvent, KnowledgeEnemyState oldValue, KnowledgeEnemyState newValue)
            {
                if (newValue.EntityId == Player.LocalEntityId)
                {
                    LoadCreatures();
                }
            }

            private void OnEntityNavigation(EntityType entityType, int entityId, EntityDetailTab detailTab, int interactionId) =>
                Props.entityNavigationAction?.Invoke(entityType, entityId, detailTab, interactionId);
        }

        [RishValueType]
        public struct CreaturesScreenProps
        {
            public int initialSelectedEntityId;
            public EntityDetailTab initialDetailTab;
            public int initialInteractionId;

            [IgnoreComparison]
            public Action<EntityType, int, EntityDetailTab, int> entityNavigationAction;
        }

        [RishValueType]
        public struct CreaturesScreenState
        {
            public RishList<EntityInfo> creatures;
            public int acquiredCount;
            public int unacquiredCount;
            public EntityInfo? selectedEntity;
        }
    }
}