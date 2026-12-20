using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class ItemsScreen : RishElement<ItemsScreenProps, ItemsScreenState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.KnowledgeItemState.OnUpdate += KnowledgeItemState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.KnowledgeItemState.OnUpdate -= KnowledgeItemState_OnUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                if (Props.initialSelectedEntityId != 0 && !Discovery.DiscoveredItem(Props.initialSelectedEntityId))
                {
                    SpacetimeService.conn.Reducers.DiscoverItem(Props.initialSelectedEntityId);
                }

                LoadItems();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                var itemDesc = State.selectedEntity.HasValue ? ItemDesc.Get(State.selectedEntity.Value.id) : null;

                return HStack.Create(
                    className: "flex-grow-1",
                    gap: 3,
                    children: new Children
                    {
                        EntitySelector.Create(
                            initialSelectedEntityId: Props.initialSelectedEntityId,
                            acquiredCount: State.acquiredCount,
                            unacquiredCount: State.unacquiredCount,
                            entityType: EntityType.Item,
                            entitySize: EntitySize.Small,
                            entities: State.items,
                            entitySelectedAction: Sappy.SetSelectedEntity),
                        itemDesc != null
                            ? EntityDetails.Create(
                                key: (ulong)State.selectedEntity.Value.id,
                                type: EntityType.Item,
                                id: State.selectedEntity.Value.id,
                                acquired: State.selectedEntity.Value.acquired,
                                iconAddress: itemDesc.IconAssetName,
                                tier: State.selectedEntity.Value.tier,
                                tag: itemDesc.Tag,
                                name: State.selectedEntity.Value.name,
                                rarity: itemDesc.Rarity,
                                initialTab: Props.initialSelectedEntityId == State.selectedEntity.Value.id ? Props.initialDetailTab : EntityDetailTab.Obtain,
                                initialInteractionId: Props.initialSelectedEntityId == State.selectedEntity.Value.id ? Props.initialInteractionId : 0,
                                entityNavigationAction: SappyProps.EntityNavigationAction)
                            : Element.Null
                    });
            }

            [SapTarget]
            private void SetSelectedEntity(EntityInfo v) => SetSelectedEntity((EntityInfo?)v);

            private void LoadItems()
            {
                using (ManagedContext.New())
                {
                    var items = new RishList<EntityInfo>();
                    var acquiredCount = 0;
                    var unacquiredCount = 0;

                    foreach (var knowledgeEntry in KnowledgeItemState.Get(Player.LocalEntityId).Entries)
                    {
                        if (knowledgeEntry.State == KnowledgeState.Unknown || !ItemDesc.TryGet(knowledgeEntry.Id, out var itemDesc) || !itemDesc.CompendiumEntry) continue;

                        items.Add(new EntityInfo
                        {
                            id = knowledgeEntry.Id,
                            name = itemDesc.Name,
                            acquired = knowledgeEntry.State == KnowledgeState.Acquired,
                            tier = itemDesc.Tier,
                            rarity = itemDesc.Rarity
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

                    SetItems(items);
                    SetAcquiredCount(acquiredCount);
                    SetUnacquiredCount(unacquiredCount);
                }
            }

            private void KnowledgeItemState_OnUpdate(EventContext dbEvent, KnowledgeItemState oldValue, KnowledgeItemState newValue)
            {
                if (newValue.EntityId == Player.LocalEntityId)
                {
                    LoadItems();
                }
            }
        }

        [RishValueType]
        public struct ItemsScreenProps
        {
            public int initialSelectedEntityId;
            public EntityDetailTab initialDetailTab;
            public int initialInteractionId;

            [IgnoreComparison]
            public Action<EntityType, int, EntityDetailTab, int> entityNavigationAction;
        }

        [RishValueType]
        public struct ItemsScreenState
        {
            public RishList<EntityInfo> items;
            public int acquiredCount;
            public int unacquiredCount;
            public EntityInfo? selectedEntity;
        }
    }
}