using System;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class CreatureConcept : RishElement<CreatureConceptProps>
    {
        protected override Element Render()
        {
            if (!EnemyDesc.TryGet(Props.enemyType, out var desc)) return Element.Null;

            var frame = EntityFrame.Create(
                size: EntityFrame.Size.Medium,
                tier: desc.Tier,
                rarity: desc.Rarity,
                iconSpriteAddress: desc.IconAddress,
                isNew: Props.isNew,
                selectable: Props.selectable,
                selected: Props.selected,
                buttonType: Props.buttonType,
                action: OnAction,
                inspectAction: OnInspectAction);

            return CreatureTooltip.Create(
                type: (EnemyType)desc.EnemyType,
                content: frame,
                anchor: Props.tooltipAnchor,
                hideButtons: Props.hideButtonsInTooltip,
                hideOpenInCompendium: Props.hideOpenInCompendiumInTooltip);
        }

        private void OnAction() => Props.action?.Invoke();

        private void OnInspectAction() => UIState.Open(ModalType.Compendium, new CompendiumModalProps
        {
            initialTab = CompendiumModal.Tab.Creatures,
            initialSelectedEntityId = (int)Props.enemyType
        });
    }

    [RishValueType]
    public struct CreatureConceptProps
    {
        public EnemyType enemyType;
        public bool isNew;

        public bool selectable;
        public bool selected;
        public bool hideButtonsInTooltip;
        public bool hideOpenInCompendiumInTooltip;

        public ButtonType buttonType;

        public TooltipAnchor? tooltipAnchor;

        [IgnoreComparison]
        public Action action;
    }
}