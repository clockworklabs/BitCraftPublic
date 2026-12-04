using System;
using BitCraft.Spacetime;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class CollectibleInstance : RishElement<CollectibleInstanceProps>
    {
        protected override Element Render()
        {
            var id = Props.id;
            var quantity = Props.quantity;
            if (id <= 0 || quantity <= 0 || !CollectibleDesc.TryGet(id, out var collectible))
            {
                return EntityFrame.Create(size: EntityFrame.Size.Medium);
            }

            var frame = EntityFrame.Create(
                size: EntityFrame.Size.Medium,
                rarity: collectible.CollectibleRarity,
                iconSpriteAddress: collectible.IconAssetName,
                quantity: Props.quantity,
                isNew: Props.isNew,
                badges: Props.badges | (Props.isActivated ? EntityBadges.Equipped : EntityBadges.None),
                disabled: Props.disabled,
                selectable: Props.selectable,
                selected: Props.selected,
                buttonType: Props.buttonType,
                action: SappyProps.Action,
                inspectAction: Sappy.InspectInCompendium);

            return CollectibleTooltip.Create(
                id: Props.id,
                content: frame,
                anchor: Props.tooltipAnchor,
                hideOpenInCompendium: Props.hideOpenInCompendiumInTooltip);
        }

        [SapTarget]
        private void InspectInCompendium() => UIState.Open(ModalType.Compendium, new CompendiumModalProps
        {
            initialTab = CompendiumModal.Tab.Collection,
            initialSelectedEntityId = Props.id
        });
    }

    [RishValueType]
    public struct CollectibleInstanceProps
    {
        public int id;
        public int quantity;
        public bool isNew;
        public EntityBadges badges;
        public bool isActivated;
        public bool disabled;

        public bool selectable;
        public bool selected;
        public bool hideOpenInCompendiumInTooltip;

        public ButtonType buttonType;

        public TooltipAnchor? tooltipAnchor;

        [IgnoreComparison]
        public Action action;
    }
}