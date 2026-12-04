using System;
using BitCraft.Spacetime;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class CargoConcept : RishElement<CargoConceptProps, CargoConceptState>, IMountingListener, IPropsListener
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
            var cargo = CargoDesc.Get(Props.id);
            if (cargo == null)
            {
                return EntityFrame.Create(size: EntityFrame.Size.Large);
            }

            var badges = (EntityBadges)Props.badges;
            if (!State.acquired)
            {
                badges |= EntityBadges.Unacquired;
            }

            var frame = EntityFrame.Create(
                size: EntityFrame.Size.Large,
                tier: cargo.Tier,
                rarity: cargo.Rarity,
                iconSpriteAddress: cargo.IconAssetName,
                isNew: Props.isNew,
                badges: badges,
                selectable: Props.selectable,
                selected: Props.selected,
                buttonType: Props.buttonType,
                action: Sappy.OnAction,
                inspectAction: Sappy.OnInspectAction);

            return CargoTooltip.Create(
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
            Props.advancedAction?.Invoke(ItemType.Cargo, Props.id);
        }

        [SapTarget]
        private void OnInspectAction() => UIState.Open(ModalType.Compendium, new CompendiumModalProps
        {
            initialTab = CompendiumModal.Tab.Cargo,
            initialSelectedEntityId = Props.id
        });

        private void OnKnowledgeUpdate(EventContext dbEvent, KnowledgeCargoState oldValue, KnowledgeCargoState newValue) => SetupAcquired();

        private void SetupAcquired() => SetAcquired(Discovery.AcquiredCargo(Props.id));
    }

    [RishValueType]
    public struct CargoConceptProps
    {
        public int id;
        public bool isNew;
        public CargoBadges badges;
        public bool selectable;
        public bool selected;
        public bool hideButtonsInTooltip;
        public bool hideOpenInCompendiumInTooltip;

        public ButtonType buttonType;

        public TooltipAnchor? tooltipAnchor;

        [IgnoreComparison]
        public Action action;

        [IgnoreComparison]
        public Action<ItemType, int> advancedAction; //Needed for compendium navigation
    }

    [RishValueType]
    public struct CargoConceptState
    {
        public bool acquired;
    }
}