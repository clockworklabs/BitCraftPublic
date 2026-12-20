using System.Linq;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class LocationNotifications
    {
        public partial class SettlementNotification : RishElement<SettlementNotificationProps, SettlementNotificationState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.ClaimState.OnUpdate += OnClaimDescriptionUpdate;
                SpacetimeService.conn.Db.ClaimMemberState.OnInsert += ClaimMemberState_OnInsert;
                SpacetimeService.conn.Db.ClaimMemberState.OnDelete += ClaimMemberState_OnDelete;
                SpacetimeService.global.Db.EmpireSettlementState.OnInsert += OnEmpireSettlementInsert;
                SpacetimeService.global.Db.EmpireSettlementState.OnUpdate += OnEmpireSettlementUpdate;
                SpacetimeService.global.Db.EmpireState.OnUpdate += OnEmpireUpdate;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.ClaimState.OnUpdate -= OnClaimDescriptionUpdate;
                SpacetimeService.conn.Db.ClaimMemberState.OnInsert -= ClaimMemberState_OnInsert;
                SpacetimeService.conn.Db.ClaimMemberState.OnDelete -= ClaimMemberState_OnDelete;
                SpacetimeService.global.Db.EmpireSettlementState.OnInsert -= OnEmpireSettlementInsert;
                SpacetimeService.global.Db.EmpireSettlementState.OnUpdate -= OnEmpireSettlementUpdate;
                SpacetimeService.global.Db.EmpireState.OnUpdate -= OnEmpireUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                Setup(ClaimState.Get(Props.entityId));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => AbstractNotification.Create(
                isLeaving: Props.isLeaving,
                name: I18N.DontLocalize(State.name),
                subtitle: State.empireEntityId > 0 ? $"Aligned with {{0}}|~{I18N.DontLocalize(State.empireName)}" : null,
                isHome: State.isHome,
                empireEntityId: State.empireEntityId);

            private void OnClaimDescriptionUpdate(EventContext ctx, ClaimState oldValue, ClaimState newValue)
            {
                if (newValue.EntityId != Props.entityId) return;

                Setup(newValue);
            }
            private void ClaimMemberState_OnInsert(EventContext context, ClaimMemberState row)
            {
                if (row.PlayerEntityId == Player.LocalEntityId && row.ClaimEntityId == Props.entityId)
                {
                    SetIsHome(true);
                }
            }
            private void ClaimMemberState_OnDelete(EventContext context, ClaimMemberState row)
            {
                if (row.PlayerEntityId == Player.LocalEntityId && row.ClaimEntityId == Props.entityId)
                {
                    SetIsHome(false);
                }
            }
            private void OnEmpireSettlementInsert(Global.EventContext ctx, Global.EmpireSettlementState newValue)
            {
                if (newValue.BuildingEntityId != Props.entityId) return;

                Setup(newValue);
            }
            private void OnEmpireSettlementUpdate(Global.EventContext ctx, Global.EmpireSettlementState oldValue, Global.EmpireSettlementState newValue)
            {
                if (newValue.BuildingEntityId != Props.entityId) return;

                Setup(newValue);
            }
            private void OnEmpireUpdate(Global.EventContext ctx, Global.EmpireState oldValue, Global.EmpireState newValue)
            {
                if (newValue.EntityId != State.empireEntityId) return;

                Setup(newValue);
            }

            private void Setup(ClaimState state)
            {
                SetName(state?.CensoredName);
                SetBuildingEntityId(state?.OwnerBuildingEntityId ?? 0);
                SetIsHome(state?.Members.Any(m => m.PlayerEntityId == Player.LocalEntityId) ?? false);
            }
            private void SetBuildingEntityId(ulong value)
            {
                RishSetBuildingEntityId(value);

                Setup(Global.EmpireSettlementState.Get(value));
            }
            private void Setup(Global.EmpireSettlementState state)
            {
                var entityId = state?.EmpireEntityId ?? 0;
                SetEmpireEntityId(entityId);
                Setup(Global.EmpireState.Get(entityId));
            }
            private void Setup(Global.EmpireState state) => SetEmpireName(state?.CensoredName);
        }

        [RishValueType]
        public struct SettlementNotificationProps
        {
            public ulong entityId;
            public bool isLeaving;
        }

        [RishValueType]
        public struct SettlementNotificationState
        {
            public RishString name;
            public ulong buildingEntityId;
            public bool isHome;
            public ulong empireEntityId;
            public RishString empireName;
        }
    }
}