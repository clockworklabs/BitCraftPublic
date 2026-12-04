using System;
using BitCraft.Spacetime;
using RishUI;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class ItemConcept : RishElement<ItemConceptProps, ItemConceptState>, IMountingListener, IPropsListener
    {
        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.KnowledgeItemState.OnUpdate += OnKnowledgeUpdate;
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.KnowledgeItemState.OnUpdate -= OnKnowledgeUpdate;
        }

        void IPropsListener.PropsDidChange()
        {
            SetupAcquired();
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render()
        {
            if (!ItemDesc.TryGet(Props.id, out var item))
            {
                return AbstractFrame.Create(
                    size: AbstractFrame.Size.Small
                );
            }

            if (!item.CompendiumEntry && item.ItemListId <= 0)
            {
                Debug.LogError($"We should never show item {item.Name} ({Props.id}).");
            }

            if (Props.showItemList && item.ItemListId > 0)
            {
                return ItemListConcept.Create(
                    colsCount: Props.listColsCount,
                    itemListId: item.ItemListId,
                    selectable: Props.selectable,
                    advancedAction: Props.advancedAction);
            }

            var badges = (EntityBadges)Props.badges;
            if (!State.acquired)
            {
                badges |= EntityBadges.Unacquired;
            }

            var sprite = ItemDesc.IconAssetNameParsed(item.Id, 1);
            var frame = EntityFrame.Create(
                size: EntityFrame.Size.Small,
                tier: item.Tier,
                rarity: item.Rarity,
                iconSpriteAddress: sprite,
                isNew: Props.isNew,
                badges: badges,
                disabled: Props.disabled,
                error: Props.error,
                selectable: Props.selectable,
                selected: Props.selected,
                buttonType: Props.buttonType,
                action: Sappy.OnAction,
                inspectAction: Sappy.OnInspectAction);

            return ItemTooltip.Create(
                id: Props.id,
                content: frame,
                anchor: Props.tooltipAnchor,
                hideButtons: Props.hideButtonsInTooltip,
                hideOpenInCompendium: Props.hideOpenInCompendiumInTooltip);
        }

        [SapTarget]
        private void OnAction()
        {
            Props.action?.Invoke();
            Props.advancedAction?.Invoke(ItemType.Item, Props.id);
        }

        [SapTarget]
        private void OnInspectAction() => UIState.Open(ModalType.Compendium, new CompendiumModalProps
        {
            initialTab = CompendiumModal.Tab.Items,
            initialSelectedEntityId = Props.id
        });

        private void OnKnowledgeUpdate(EventContext dbEvent, KnowledgeItemState oldValue, KnowledgeItemState newValue) => SetupAcquired();

        private void SetupAcquired() => SetAcquired(Discovery.AcquiredItem(Props.id));
    }

    [RishValueType]
    public struct ItemConceptProps
    {
        public int id;
        public bool isNew;
        public ItemBadges badges;
        public bool showItemList;

        public bool disabled;
        public bool error;

        public bool selectable;
        public bool selected;

        public ButtonType buttonType;

        public TooltipAnchor? tooltipAnchor;
        
        public bool hideButtonsInTooltip;
        public bool hideOpenInCompendiumInTooltip;
        
        public int? listColsCount;

        public Action action;
        public Action<ItemType, int> advancedAction; //Needed for compendium navigation
    }

    [RishValueType]
    public struct ItemConceptState
    {
        public bool acquired;
    }
}