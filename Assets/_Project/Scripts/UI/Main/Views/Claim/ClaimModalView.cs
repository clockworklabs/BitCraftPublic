using System;
using BitCraft.Spacetime;
using RishUI;
using System.Linq;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class ClaimModalView : RishElement<ClaimModalViewProps, ClaimModalViewState>, IMountingListener, IPropsListener
    {
        public static event EmpireInspectionEvent OnEmpireInspection;

        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.ClaimState.OnUpdate += ClaimState_OnUpdate;
            SpacetimeService.conn.Db.ClaimState.OnDelete += ClaimState_OnDelete;
            SpacetimeService.conn.Db.ClaimMemberState.OnInsert += ClaimMemberState_OnInsert;
            SpacetimeService.conn.Db.ClaimMemberState.OnUpdate += ClaimMemberState_OnUpdate;
            SpacetimeService.conn.Db.ClaimMemberState.OnDelete += ClaimMemberState_OnDelete;
            PopupEvents.RaiseModalEvent(ModalType.Claims, true);
        }

        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.ClaimState.OnUpdate -= ClaimState_OnUpdate;
            SpacetimeService.conn.Db.ClaimState.OnDelete -= ClaimState_OnDelete;
            SpacetimeService.conn.Db.ClaimMemberState.OnInsert -= ClaimMemberState_OnInsert;
            SpacetimeService.conn.Db.ClaimMemberState.OnUpdate -= ClaimMemberState_OnUpdate;
            SpacetimeService.conn.Db.ClaimMemberState.OnDelete -= ClaimMemberState_OnDelete;
            PopupEvents.RaiseModalEvent(ModalType.Claims, false);
        }

        void IPropsListener.PropsDidChange()
        {
            SetupMembersCount();
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render()
        {
            if (State.membersCount <= 0)
            {
                return InactiveView.Create(claimEntityId: Props.claimEntityId);
            }

            return ActiveView.Create(
                buildingEntityId: Props.buildingEntityId,
                claimEntityId: Props.claimEntityId,
                onOverlay: Sappy.OnOverlay,
                onEmpireInspection: Sappy.InspectEmpire.Callback);
        }

        [SapTarget(typeof(EmpireInspectionEvent))]
        private void InspectEmpire(ulong buildingEntityId, ulong empireEntityId) => OnEmpireInspection?.Invoke(buildingEntityId, empireEntityId);

        [SapTarget]
        private void OnOverlay(Element content) => OnOverlay(new ModalOverlay
        {
            border = RTLDetails.Simple(),
            content = content
        });

        private void ClaimState_OnDelete(EventContext dbEvent, ClaimState deletedValue)
        {
            if (deletedValue.EntityId != Props.claimEntityId) return;

            UIState.Close(ModalType.Claims);
        }

        private void ClaimState_OnUpdate(EventContext dbEvent, ClaimState oldValue, ClaimState newValue)
        {
            if (newValue.EntityId != Props.claimEntityId) return;

            SetupMembersCount();
        }

        private void ClaimMemberState_OnInsert(EventContext context, ClaimMemberState row)
        {
            if (row.ClaimEntityId == Props.claimEntityId)
            {
                SetupMembersCount();
            }
        }

        private void ClaimMemberState_OnUpdate(EventContext context, ClaimMemberState oldRow, ClaimMemberState newRow)
        {
            if (newRow.ClaimEntityId == Props.claimEntityId)
            {
                SetupMembersCount();
            }
        }

        private void ClaimMemberState_OnDelete(EventContext context, ClaimMemberState row)
        {
            if (row.ClaimEntityId == Props.claimEntityId)
            {
                SetupMembersCount();
            }
        }

        private void SetupMembersCount() => SetMembersCount(SpacetimeService.conn.Db.ClaimMemberState.ClaimEntityId.Filter(Props.claimEntityId).Count());
    }

    [RishValueType]
    public struct ClaimModalViewProps
    {
        public ulong claimEntityId;
        public ulong buildingEntityId;

        [IgnoreComparison]
        public Action<ModalOverlay> onOverlay;
    }

    [RishValueType]
    public struct ClaimModalViewState
    {
        public int membersCount;
    }
}