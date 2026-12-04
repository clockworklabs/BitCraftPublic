using System;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    [Flags]
    public enum ItemBadges { None = EntityBadges.None, Sufficient = EntityBadges.Sufficient, Locked = EntityBadges.Locked }

    public partial class ItemInstance : RishElement<ItemInstanceProps, ItemInstanceState>, IMountingListener, IPropsListener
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
            var id = Props.id;
            var quantity = Props.quantity;

            if (id <= 0 || !ItemDesc.TryGet(id, out var item))
            {
                return SimpleTooltip.Create(
                     content: AbstractFrame.Create(
                         size: AbstractFrame.Size.Small,
                         disabled: Props.disabled,
                         hovered: Props.hovered,
                         icon: Props.placeholderIcon.IsEmpty
                             ? Element.Null
                             : Div.Create(
                                 className: new ClassName
                                 {
                                    "themed",
                                    "text-wine--2",
                                    "item-placeholder-icon"
                                 },
                                 children: Icon.Create(size: 4, symbol: Props.placeholderIcon))),
                     text: Props.placeholderTooltipText,
                     showTip: true);
            }

            if (item.ItemListId > 0)
            {
                return Props.ignoreItemList
                    ? ItemConcept.Create(
                        id: id,
                        isNew: Props.isNew,
                        badges: Props.badges,
                        disabled: Props.disabled,
                        error: Props.error,
                        selectable: Props.selectable,
                        selected: Props.selected,
                        buttonType: Props.buttonType,
                        action: Props.action)
                    : ItemListInstance.Create(
                        colsCount: Props.listColsCount,
                        itemListId: item.ItemListId,
                        disabled: Props.disabled,
                        error: Props.error,
                        selectable: Props.selectable,
                        quantity: Props.quantity,
                        advancedAction: Props.advancedAction);
            }

            var badges = (EntityBadges)Props.badges;
            if (!State.acquired)
            {
                badges |= EntityBadges.Unacquired;
            }

            var frame = EntityFrame.Create(
                size: EntityFrame.Size.Small,
                tier: item.Tier,
                rarity: item.Rarity,
                iconSpriteAddress: ItemDesc.IconAssetNameParsed(item.Id, quantity.max),
                quantity: Props.quantity,
                durability: Props.durability,
                maxDurability: item.Durability,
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
                durability: Props.durability,
                maxDurability: item.Durability,
                anchor: Props.tooltipAnchor,
                primaryAction: Props.primaryAction,
                showActions: Props.showActionsInTooltip,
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
    public struct ItemInstanceProps
    {
        public int id;
        public QuantityRange quantity;
        public int? durability;
        // public int? maxDurability;
        public bool isNew;
        public ItemBadges badges;
        public bool disabled;
        public bool error;
        public bool ignoreItemList;
        public bool hovered;

        public bool selectable;
        public bool selected;

        public ButtonType buttonType;

        public RishString placeholderIcon;
        public RishString placeholderTooltipText;

        public RishString primaryAction;
        public bool showActionsInTooltip;
        public bool hideOpenInCompendiumInTooltip;
        public TooltipAnchor? tooltipAnchor;

        public int? listColsCount;

        public Action action;
        public Action<ItemType, int> advancedAction; //Needed for compendium navigation
    }

    [RishValueType]
    public struct ItemInstanceState
    {
        public bool acquired;
    }
}