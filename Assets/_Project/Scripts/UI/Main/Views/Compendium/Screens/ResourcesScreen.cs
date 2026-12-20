using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class ResourcesScreen : RishElement<ResourcesScreenProps, ResourcesScreenState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.KnowledgeResourceState.OnUpdate += KnowledgeResourceState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.KnowledgeResourceState.OnUpdate -= KnowledgeResourceState_OnUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                if (Props.initialSelectedEntityId != 0 && !Discovery.DiscoveredResource(Props.initialSelectedEntityId))
                {
                    SpacetimeService.conn.Reducers.DiscoverResource(Props.initialSelectedEntityId);
                }

                LoadResources();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                var resourceDesc = State.selectedEntity.HasValue ? ResourceDesc.Get(State.selectedEntity.Value.id) : null;

                return HStack.Create(
                    className: "flex-grow-1",
                    gap: 3,
                    children: new Children
                    {
                        EntitySelector.Create(
                            initialSelectedEntityId: Props.initialSelectedEntityId,
                            acquiredCount: State.acquiredCount,
                            unacquiredCount: State.unacquiredCount,
                            entityType: EntityType.Resource,
                            entitySize: EntitySize.Medium,
                            entities: State.resources,
                            entitySelectedAction: SetSelectedEntity),

                        VStack.Create(
                            className: "flex-grow-1",
                            children: new Children
                            {
#if !BITCRAFT_PRODUCTION
                                (CheatModes.IsGameMaster && CheatModes.PlaceFromCompendium && CheatModes.TargetFloat.HasValue && resourceDesc != null)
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
                            resourceDesc != null
                                ? EntityDetails.Create(
                                    key: (ulong)State.selectedEntity.Value.id,
                                    type: EntityType.Resource,
                                    id: State.selectedEntity.Value.id,
                                    acquired: State.selectedEntity.Value.acquired,
                                    iconAddress: resourceDesc.IconAssetName,
                                    tier: State.selectedEntity.Value.tier,
                                    tag: resourceDesc.Tag,
                                    name: State.selectedEntity.Value.name,
                                    rarity: resourceDesc.Rarity,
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

                int resourceId = State.selectedEntity.Value.id;

                // Send request
                FloatHexTile targetFloat = CheatModes.TargetFloat.Value;
                HexDirection hexDirection = (HexDirection)0;

                RequestManager.Shared.CheatPlaceCompendiumResource((SmallHexTile)targetFloat, hexDirection, resourceId);

                // Clean up ... Similar to: UniqueModal.CloseWindow()
                UIState.Close(ModalType.Compendium);
            }
#endif
            private void LoadResources()
            {

                using (ManagedContext.New())
                {
                    var resources = new RishList<EntityInfo>();
                    var acquiredCount = 0;
                    var unacquiredCount = 0;

                    foreach (var knowledgeEntry in KnowledgeResourceState.Get(Player.LocalEntityId).Entries)
                    {
                        var resourceDesc = ResourceDesc.Get(knowledgeEntry.Id);
                        if (knowledgeEntry.State == KnowledgeState.Unknown || resourceDesc == null ||
                            !resourceDesc.CompendiumEntry)
                        {
                            continue;
                        }

                        resources.Add(new EntityInfo
                        {
                            id = knowledgeEntry.Id,
                            name = resourceDesc.Name,
                            acquired = knowledgeEntry.State == KnowledgeState.Acquired,
                            tier = resourceDesc.Tier,
                            rarity = resourceDesc.Rarity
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

                    SetResources(resources);
                    SetAcquiredCount(acquiredCount);
                    SetUnacquiredCount(unacquiredCount);
                }
            }

            private void KnowledgeResourceState_OnUpdate(EventContext dbEvent, KnowledgeResourceState oldValue, KnowledgeResourceState newValue)
            {
                if (newValue.EntityId == Player.LocalEntityId)
                {
                    LoadResources();
                }
            }
            private void OnEntityNavigation(EntityType entityType, int entityId, EntityDetailTab detailTab, int interactionId) =>
                Props.entityNavigationAction?.Invoke(entityType, entityId, detailTab, interactionId);
        }

        [RishValueType]
        public struct ResourcesScreenProps
        {
            public int initialSelectedEntityId;
            public EntityDetailTab initialDetailTab;
            public int initialInteractionId;

            [IgnoreComparison]
            public Action<EntityType, int, EntityDetailTab, int> entityNavigationAction;
        }

        [RishValueType]
        public struct ResourcesScreenState
        {
            public RishList<EntityInfo> resources;
            public int acquiredCount;
            public int unacquiredCount;
            public EntityInfo? selectedEntity;
        }
    }
}