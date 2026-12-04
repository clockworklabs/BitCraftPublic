using System;
using BitCraft.Spacetime;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class ResourceConcept : RishElement<ResourceConceptProps>
    {
        protected override Element Render()
        {
            if (!ResourceDesc.TryGet(Props.id, out var resource))
            {
                return AbstractFrame.Create(
                    size: AbstractFrame.Size.Medium
                // disabled: true
                );
            }

            if (!resource.CompendiumEntry)
            {
                Debug.LogError($"We should never show resource {resource.Name} ({Props.id}).");
            }

            var frame = EntityFrame.Create(
                size: EntityFrame.Size.Medium,
                tier: resource.Tier,
                rarity: resource.Rarity,
                iconSpriteAddress: resource.IconAssetName,
                isNew: Props.isNew,
                selectable: Props.selectable,
                selected: Props.selected,
                buttonType: Props.buttonType,
                action: OnAction,
                inspectAction: OnInspectAction);

            return ResourceTooltip.Create(
                id: Props.id,
                content: frame,
                anchor: Props.tooltipAnchor,
                hideButtons: Props.hideButtonsInTooltip,
                hideOpenInCompendium: Props.hideOpenInCompendiumInTooltip);
        }

        private void OnAction() => Props.action?.Invoke();

        private void OnInspectAction() => UIState.Open(ModalType.Compendium, new CompendiumModalProps
        {
            initialTab = CompendiumModal.Tab.Resources,
            initialSelectedEntityId = Props.id
        });
    }

    [RishValueType]
    public struct ResourceConceptProps
    {
        public int id;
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