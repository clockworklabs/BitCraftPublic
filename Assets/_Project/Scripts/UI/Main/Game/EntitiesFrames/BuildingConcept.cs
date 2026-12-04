using System;
using BitCraft.Spacetime;
using RishUI;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class BuildingConcept : RishElement<StructureConceptProps, BuildingConceptState>, IMountingListener, IPropsListener
    {
        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.KnowledgeBuildingState.OnUpdate += OnKnowledgeUpdate;
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.KnowledgeBuildingState.OnUpdate -= OnKnowledgeUpdate;
        }

        void IPropsListener.PropsDidChange()
        {
            SetupAcquired();
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render()
        {
            var building = BuildingDesc.Get(Props.id);

            if (!building.ShowInCompendium)
            {
                // Disabling until we remove targeting these
                //Debug.LogError($"We should never show building {building.Name} ({Props.id}).");
            }

            var badges = EntityBadges.None;
            if (!State.acquired &&
                !Props.doNotDisplayUnacquiredBadge)
            {
                badges |= EntityBadges.Unacquired;
            }

            var frame = EntityFrame.Create(
                size: EntityFrame.Size.Medium,
                tier: building.Level,
                /*rarity: resource.Rarity, */
                rarity: Rarity.Basic(),
                iconSpriteAddress: building.IconAssetName,
                isNew: Props.isNew,
                badges: badges,
                selectable: Props.selectable,
                selected: Props.selected,
                buttonType: Props.buttonType,
                action: Sappy.OnAction,
                inspectAction: Sappy.OnInspectAction);

            return BuildingTooltip.Create(
                id: Props.id,
                content: frame,
                anchor: Props.tooltipAnchor,
                hideButtons: Props.hideButtonsInTooltip,
                hideOpenInCompendium: Props.hideOpenInCompendiumInTooltip);
        }

        [SapTarget]
        private void OnAction() => Props.action?.Invoke();

        [SapTarget]
        private void OnInspectAction()
        {
            ConstructionController.ExitConstructionMode();
            UIState.Open(ModalType.Compendium, new CompendiumModalProps
            {
                initialTab = CompendiumModal.Tab.Structures,
                initialSelectedEntityId = Props.id
            });
        }

        private void OnKnowledgeUpdate(EventContext dbEvent, KnowledgeBuildingState oldValue, KnowledgeBuildingState newValue) => SetupAcquired();

        private void SetupAcquired() => SetAcquired(Discovery.AcquiredBuilding(Props.id));
    }

    [RishValueType]
    public struct StructureConceptProps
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

        public bool doNotDisplayUnacquiredBadge;
    }

    [RishValueType]
    public struct BuildingConceptState
    {
        public bool acquired;
    }
}