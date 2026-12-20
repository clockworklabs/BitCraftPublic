using System;
using BitCraft.Onboarding.New;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Unity.Entities;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class StructuresScreen : RishElement<StructuresScreenProps, StructuresScreenState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.KnowledgeBuildingState.OnUpdate += KnowledgeBuildingState_OnUpdate;
                OnboardingFeatures.OnFeatureEnabled += OnboardingFeatures_OnFeatureEnabled;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.KnowledgeBuildingState.OnUpdate -= KnowledgeBuildingState_OnUpdate;
                OnboardingFeatures.OnFeatureEnabled -= OnboardingFeatures_OnFeatureEnabled;
            }

            void IPropsListener.PropsDidChange()
            {
                if (Props.initialSelectedEntityId != 0 && !Discovery.DiscoveredBuilding(Props.initialSelectedEntityId))
                {
                    SpacetimeService.conn.Reducers.DiscoverBuilding(Props.initialSelectedEntityId);
                }

                LoadStructures();
                SetIsBuildButtonEnabled(OnboardingFeatures.IsEnabled(OnboardingFeatures.Feature.Build));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                var buildingDesc = State.selectedEntity.HasValue ? BuildingDesc.Get(State.selectedEntity.Value.id) : null;
                var buildButton = SmallButton.Create(
                    label: "Build",
                    disabled: !State.isBuildButtonEnabled,
                    action: OnBuildButtonClicked);

                return HStack.Create(
                    className: "flex-grow-1",
                    gap: 3,
                    children: new Children
                    {
                        EntitySelector.Create(
                            initialSelectedEntityId: Props.initialSelectedEntityId,
                            acquiredCount: State.acquiredCount,
                            unacquiredCount: State.unacquiredCount,
                            entityType: EntityType.Building,
                            entitySize: EntitySize.Medium,
                            entities: State.structures,
                            entitySelectedAction: SetSelectedEntity),
                        buildingDesc != null
                            ? VStack.Create(
                                className: "flex-grow-1",
                                gap: 0,
                                children: new Children
                                {
                                    EntityDetails.Create(
                                        key: (ulong)State.selectedEntity.Value.id,
                                        type: EntityType.Building,
                                        id: State.selectedEntity.Value.id,
                                        acquired: State.selectedEntity.Value.acquired,
                                        iconAddress: buildingDesc.IconAssetName,
                                        tier: State.selectedEntity.Value.tier,
                                        tag: buildingDesc.Functions.Count > 0 ? BuildingTypeDesc.Get(buildingDesc.Functions[0].FunctionType).Name : string.Empty,
                                        name: State.selectedEntity.Value.name,
                                        initialTab: Props.initialSelectedEntityId == State.selectedEntity.Value.id ? Props.initialDetailTab : EntityDetailTab.Obtain,
                                        initialInteractionId: Props.initialSelectedEntityId == State.selectedEntity.Value.id ? Props.initialInteractionId : 0,
                                        entityNavigationAction: OnEntityNavigation),
                                    !State.isBuildButtonEnabled
                                        ? SimpleTooltip.Create(
                                            content: buildButton,
                                            text: "You haven't learned to build yet",
                                            showTip: true)
                                        : buildButton
                                })
                            : Element.Null
                    });
            }

            private void SetSelectedEntity(EntityInfo v) => SetSelectedEntity((EntityInfo?)v);

            private void LoadStructures()
            {

                using (ManagedContext.New())
                {
                    var structures = new RishList<EntityInfo>();
                    var acquiredCount = 0;
                    var unacquiredCount = 0;

                    foreach (var knowledgeEntry in KnowledgeBuildingState.Get(Player.LocalEntityId).Entries)
                    {
                        var buildingDesc = BuildingDesc.Get(knowledgeEntry.Id);
                        if (knowledgeEntry.State == KnowledgeState.Unknown || buildingDesc == null ||
                            !buildingDesc.ShowInCompendium)
                        {
                            continue;
                        }

                        structures.Add(new EntityInfo
                        {
                            id = knowledgeEntry.Id,
                            name = buildingDesc.Name,
                            acquired = knowledgeEntry.State == KnowledgeState.Acquired,
                            tier = buildingDesc.Level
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

                    SetStructures(structures);
                    SetAcquiredCount(acquiredCount);
                    SetUnacquiredCount(unacquiredCount);
                }
            }

            private void KnowledgeBuildingState_OnUpdate(EventContext dbEvent, KnowledgeBuildingState oldValue, KnowledgeBuildingState newValue)
            {
                if (newValue.EntityId == Player.LocalEntityId)
                {
                    LoadStructures();
                }
            }

            private void OnboardingFeatures_OnFeatureEnabled(OnboardingFeatures.Feature feature)
            {
                if (feature == OnboardingFeatures.Feature.Build)
                {
                    SetIsBuildButtonEnabled(true);
                }
            }

            private void OnEntityNavigation(EntityType entityType, int entityId, EntityDetailTab detailTab, int interactionId) =>
                Props.entityNavigationAction?.Invoke(entityType, entityId, detailTab, interactionId);

            private void OnBuildButtonClicked()
            {
                if (!State.selectedEntity.HasValue || !ConstructionRecipeDesc.TryGetByBuildingId(State.selectedEntity.Value.id, out var constructionRecipeDesc))
                {
                    return;
                }

                UIState.Close(ModalType.Compendium);
                ConstructionController.EnterConstructionMode();
                ConstructionController.StartConstruction(Player.Local.SmallHexTileCoordinates.Neighbor(HexDirection.Ne), constructionRecipeDesc);
            }
        }

        [RishValueType]
        public struct StructuresScreenProps
        {
            public int initialSelectedEntityId;
            public EntityDetailTab initialDetailTab;
            public int initialInteractionId;

            [IgnoreComparison]
            public Action<EntityType, int, EntityDetailTab, int> entityNavigationAction;
        }

        [RishValueType]
        public struct StructuresScreenState
        {
            public RishList<EntityInfo> structures;
            public int acquiredCount;
            public int unacquiredCount;
            public EntityInfo? selectedEntity;
            public bool isBuildButtonEnabled;
        }
    }
}