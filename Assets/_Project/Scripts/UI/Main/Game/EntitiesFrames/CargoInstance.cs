using System;
using BitCraft.Spacetime;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    [Flags]
    public enum CargoBadges { None = EntityBadges.None, Sufficient = EntityBadges.Sufficient }

    public partial class CargoInstance : RishElement<CargoInstanceProps, CargoInstanceState>, IMountingListener, IPropsListener
    {
        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.KnowledgeCargoState.OnUpdate += OnKnowledgeUpdate;
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.KnowledgeCargoState.OnUpdate -= OnKnowledgeUpdate;
        }

        void IPropsListener.PropsDidChange()
        {
            SetupAcquired();
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render()
        {
            var hasAllowedItem = Props.allowedItemId > 0;
            var id = Props.effectiveId;
            var quantity = Props.quantity;
            if (!hasAllowedItem && (id <= 0 || quantity.IsZero))
            {
                return EntityFrame.Create(
                    size: EntityFrame.Size.Large,
                    disabled: Props.disabled,
                    hovered: Props.hovered,
                    quantity: Props.quantity,
                    placeholder: !Props.placeholderIconSpriteAddress.IsEmpty,
                    iconSpriteAddress: Props.placeholderIconSpriteAddress);
            }

            var cargo = CargoDesc.Get(id);

            var badges = (EntityBadges)Props.badges;
            if (!State.acquired && !(hasAllowedItem && quantity.IsZero))
            {
                badges |= EntityBadges.Unacquired;
            }

            var frame = EntityFrame.Create(
                size: EntityFrame.Size.Large,
                tier: cargo.Tier,
                rarity: cargo.Rarity,
                iconSpriteAddress: cargo.IconAssetName,
                quantity: Props.quantity,
                isNew: Props.isNew,
                badges: badges,
                disabled: Props.disabled,
                error: Props.error,
                hovered: Props.hovered,
                selectable: Props.selectable,
                selected: Props.selected,
                buttonType: Props.buttonType,
                action: Sappy.OnAction,
                inspectAction: Sappy.OnInspectAction);

            return CargoTooltip.Create(
                id: id,
                content: frame,
                anchor: Props.tooltipAnchor,
                showActions: Props.showActionsInTooltip,
                hideOpenInCompendium: Props.hideOpenInCompendiumInTooltip,
                primaryAction: Props.primaryAction);
        }

        [SapTarget]
        private void OnAction()
        {
            Props.action?.Invoke();
            Props.advancedAction?.Invoke(ItemType.Cargo, Props.id);
        }

        [SapTarget]
        private void OnInspectAction() => UIState.Open(ModalType.Compendium, new CompendiumModalProps
        {
            initialTab = CompendiumModal.Tab.Cargo,
            initialSelectedEntityId = Props.effectiveId
        });

        private void OnKnowledgeUpdate(EventContext dbEvent, KnowledgeCargoState oldValue, KnowledgeCargoState newValue) => SetupAcquired();

        private void SetupAcquired() => SetAcquired(Discovery.AcquiredCargo(Props.effectiveId));
    }

    [RishValueType]
    public struct CargoInstanceProps
    {
        public int id;
        public QuantityRange quantity;
        public bool isNew;
        public CargoBadges badges;
        public bool disabled;
        public bool error;
        public bool hovered;

        public bool selectable;
        public bool selected;

        public ButtonType buttonType;

        public RishString placeholderIconSpriteAddress;

        public RishString primaryAction;
        public bool showActionsInTooltip;
        public bool hideOpenInCompendiumInTooltip;
        public TooltipAnchor? tooltipAnchor;

        public int allowedItemId;

        [IgnoreComparison]
        public Action action;

        [IgnoreComparison]
        public Action<ItemType, int> advancedAction; //Needed for compendium navigation

        public int effectiveId => allowedItemId > 0 ? allowedItemId : id;
    }

    [RishValueType]
    public struct CargoInstanceState
    {
        public bool acquired;
    }
}