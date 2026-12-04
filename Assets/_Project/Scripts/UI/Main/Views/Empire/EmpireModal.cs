using BitCraft.Internationalization;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal : RishElement<NoProps, EmpireModalState>, IMountingListener, IPropsListener
    {
        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.global.Db.EmpirePlayerDataState.OnInsert += EmpirePlayerDataState_OnInsert;
            SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate += EmpirePlayerDataState_OnUpdate;
            SpacetimeService.global.Db.EmpirePlayerDataState.OnDelete += EmpirePlayerDataState_OnDelete;
            SpacetimeService.global.Db.EmpireState.OnUpdate += EmpireState_OnUpdate;
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.global.Db.EmpirePlayerDataState.OnInsert -= EmpirePlayerDataState_OnInsert;
            SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate -= EmpirePlayerDataState_OnUpdate;
            SpacetimeService.global.Db.EmpirePlayerDataState.OnDelete -= EmpirePlayerDataState_OnDelete;
            SpacetimeService.global.Db.EmpireState.OnUpdate -= EmpireState_OnUpdate;
        }
        
        void IPropsListener.PropsDidChange()
        {
            InitState();
        }
        void IPropsListener.PropsWillChange() { }


        protected override Element Render() => State.entityId != 0
            ? UniqueModal.Create(
                type: ModalType.Empire,
                size: Modal.Size.XXXL,
                title: State.name,
                subtitle: "Empire",
                overlay: State.overlay,
                content: Content.Create(entityId: State.entityId, overlayChangedAction: SappyState.SetOverlay))
            : Element.Null;

        private void InitState()
        {
            var empirePlayerDataState = SpacetimeService.global.Db.EmpirePlayerDataState.EntityId.Find(Player.LocalEntityId);
            if (empirePlayerDataState != null)
            {
                SetupState(empirePlayerDataState);
            }
        }

        private void SetupState(Global.EmpirePlayerDataState empirePlayerDataState)
        {
            var empireState = SpacetimeService.global.Db.EmpireState.EntityId.Find(empirePlayerDataState.EmpireEntityId);
            if (empireState == null)
            {
                return;
            }

            SetEntityId(empireState.EntityId);
            SetName(empireState.CensoredName);
        }

        private void EmpireState_OnUpdate(Global.EventContext context, Global.EmpireState oldRow, Global.EmpireState newRow)
        {
            if (newRow.EntityId != State.entityId)
            {
                return;
            }
            SetName(newRow.Name);
        }

        private void EmpirePlayerDataState_OnInsert(Global.EventContext dbEvent, Global.EmpirePlayerDataState insertedValue)
        {
            if (insertedValue.EntityId == Player.LocalEntityId)
            {
                SetupState(insertedValue);
            }
        }

        private void EmpirePlayerDataState_OnUpdate(Global.EventContext dbEvent, Global.EmpirePlayerDataState oldValue, Global.EmpirePlayerDataState newValue)
        {
            if (oldValue.EntityId == Player.LocalEntityId || newValue.EmpireEntityId == Player.LocalEntityId)
            {
                SetupState(newValue);
            }
        }

        private void EmpirePlayerDataState_OnDelete(Global.EventContext dbEvent, Global.EmpirePlayerDataState deletedValue)
        {
            if (deletedValue.EntityId != Player.LocalEntityId)
            {
                return;
            }

            SetEntityId(0);
            SetName(string.Empty);
        }
    }

    [RishValueType]
    public struct EmpireModalState
    {
        public ulong entityId;
        public RishString name;
        public ModalOverlay overlay;
    }
}