using System;
using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal : RishElement<CompendiumModalProps, CompendiumModalState>, IPropsListener
    {
        // Display order is independent of the enum values serialized in quest actions.
        private static readonly Tab[] TabOrder =
        {
            Tab.Items, Tab.Cargo, Tab.Creatures, Tab.Resources, Tab.Placeables,
            Tab.Structures, Tab.Collection, Tab.Biomes, Tab.Progression, Tab.Knowledge
        };

        void IPropsListener.PropsDidChange()
        {
            InitState();
        }

        void IPropsListener.PropsWillChange() { }

        protected override Element Render()
        {
            var tabs = new RishList<LargeTab>();

            foreach (var tab in TabOrder)
            {
                tabs.Add(new LargeTab
                {
                    icon = tab.GetIcon(),
                    label = tab.GetTitle(),
                    content = tab switch
                    {
                        Tab.Items => ItemsScreen.Create(
                            initialSelectedEntityId: State.selectedEntityId,
                            initialDetailTab: State.detailTab,
                            initialInteractionId: State.interactionId,
                            entityNavigationAction: Sappy.OnEntityNavigation),
                        Tab.Cargo => CargoScreen.Create(
                            initialSelectedEntityId: State.selectedEntityId,
                            initialDetailTab: State.detailTab,
                            initialInteractionId: State.interactionId,
                            entityNavigationAction: Sappy.OnEntityNavigation),
                        Tab.Creatures => CreaturesScreen.Create(
                            initialSelectedEntityId: State.selectedEntityId,
                            initialDetailTab: State.detailTab,
                            initialInteractionId: State.interactionId,
                            entityNavigationAction: Sappy.OnEntityNavigation),
                        Tab.Resources => ResourcesScreen.Create(
                            initialSelectedEntityId: State.selectedEntityId,
                            initialDetailTab: State.detailTab,
                            initialInteractionId: State.interactionId,
                            entityNavigationAction: Sappy.OnEntityNavigation),
                        Tab.Structures => StructuresScreen.Create(
                            initialSelectedEntityId: State.selectedEntityId,
                            initialDetailTab: State.detailTab,
                            initialInteractionId: State.interactionId,
                            entityNavigationAction: Sappy.OnEntityNavigation),
                        Tab.Collection => CollectionScreen.Create(
                            initialSelectedEntityId: State.selectedEntityId,
                            initialDetailTab: State.detailTab,
                            initialInteractionId: State.interactionId,
                            entityNavigationAction: Sappy.OnEntityNavigation),
                        Tab.Progression => ProgressionScreen.Create(initialSelectedId: State.selectedEntityId),
                        // Tab.Geography => GeographyScreen.Create(),
                        Tab.Knowledge => KnowledgeScreen.Create(initialSelectedEntityId: State.selectedEntityId),
                        Tab.Placeables => PlaceablesScreen.Create(
                            initialSelectedEntityId: State.selectedEntityId,
                            initialDetailTab: State.detailTab,
                            initialInteractionId: State.interactionId,
                            entityNavigationAction: Sappy.OnEntityNavigation),
                        Tab.Biomes => BiomesScreen.Create(
                            initialSelectedEntityId: State.selectedEntityId,
                            initialDetailTab: State.detailTab,
                            initialInteractionId: State.interactionId,
                            entityNavigationAction: Sappy.OnEntityNavigation),
                        // Tab.Guides => GuidesScreen.Create(),
                    }
                });
            }

            return UniqueModal.Create(
                type: ModalType.Compendium,
                size: Modal.Size.XXXL,
                title: "Compendium",
                icon: SimplifiedIcons.Compendium,
                content: LargeTabsNavigator.Create(
                    className: new ClassName
                    {
                        "flex-grow-1",
                        "ml-n4"
                    },
                    index: State.tabIndex,
                    tabs: tabs,
                    onNavigation: Sappy.OnNavigation)
            );
        }

        private void InitState()
        {
            SetTabIndex(Array.IndexOf(TabOrder, Props.initialTab));
            SetSelectedEntityId(Props.initialSelectedEntityId);
            SetDetailTab(EntityDetailTab.Obtain);
            SetInteractionId(0);
        }

        [SapTarget]
        private void OnNavigation(int index)
        {
            SetTabIndex(index);
            SetSelectedEntityId(0);
            SetDetailTab(EntityDetailTab.Obtain);
            SetInteractionId(0);
        }

        [SapTarget]
        private void OnEntityNavigation(EntityType entityType, int entityId, EntityDetailTab detailTab, int interactionId)
        {
            var tab = entityType switch
            {
                EntityType.Item => Tab.Items,
                EntityType.Cargo => Tab.Cargo,
                EntityType.Creature => Tab.Creatures,
                EntityType.Resource => Tab.Resources,
                EntityType.Building => Tab.Structures,
                EntityType.Collectible => Tab.Collection,
                EntityType.Placeable => Tab.Placeables,
                EntityType.Biome => Tab.Biomes,
                _ => throw new ArgumentOutOfRangeException(nameof(entityType), entityType, null)
            };

            SetTabIndex(Array.IndexOf(TabOrder, tab));
            SetSelectedEntityId(entityId);
            SetDetailTab(detailTab);
            SetInteractionId(interactionId);
        }
    }

    [RishValueType]
    public struct CompendiumModalProps
    {
        public CompendiumModal.Tab initialTab;
        public int initialSelectedEntityId;
    }

    [RishValueType]
    public struct CompendiumModalState
    {
        public int tabIndex;
        public int selectedEntityId;
        public CompendiumModal.EntityDetailTab detailTab;
        public int interactionId;
    }
}