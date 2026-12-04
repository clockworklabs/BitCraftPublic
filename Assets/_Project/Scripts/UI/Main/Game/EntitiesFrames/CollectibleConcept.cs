using System;
using BitCraft.Spacetime;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class CollectibleConcept : RishElement<CollectibleConceptProps>
    {
        protected override Element Render()
        {
            var collectible = CollectibleDesc.Get(Props.id);

            var frame = EntityFrame.Create(
                size: EntityFrame.Size.Medium,
                rarity: collectible.CollectibleRarity,
                iconSpriteAddress: collectible.IconAssetName,
                badges: Props.badges,
                isNew: Props.isNew,
                selectable: Props.selectable,
                selected: Props.selected,
                buttonType: Props.buttonType,
                action: SappyProps.Action,
                inspectAction: Sappy.OnInspectAction);

            return CollectibleTooltip.Create(
                id: Props.id,
                content: frame,
                anchor: Props.tooltipAnchor,
                hideButtons: Props.hideButtonsInTooltip,
                hideOpenInCompendium: Props.hideOpenInCompendiumInTooltip);
        }

        [SapTarget]
        private void OnInspectAction() => UIState.Open(ModalType.Compendium, new CompendiumModalProps
        {
            initialTab = CompendiumModal.Tab.Collection,
            initialSelectedEntityId = Props.id
        });
    }

    [RishValueType]
    public struct CollectibleConceptProps
    {
        public int id;
        public bool isNew;

        public bool selectable;
        public bool selected;
        public bool hideButtonsInTooltip;
        public bool hideOpenInCompendiumInTooltip;

        public EntityBadges badges;

        public ButtonType buttonType;

        public TooltipAnchor? tooltipAnchor;

        [IgnoreComparison]
        public Action action;
    }
}