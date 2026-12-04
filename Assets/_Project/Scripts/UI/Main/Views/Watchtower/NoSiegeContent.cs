using BitCraft.Global;
using RishUI;
using System.Linq;

namespace BitCraft.UI.Randy
{
    public partial class WatchtowerModal
    {
        public partial class NoSiegeContent : RishElement<NoSiegeContentProps, NoSiegeContentState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.EmpirePlayerDataState.OnInsert += EmpirePlayerDataState_OnInsert;
                SpacetimeService.conn.Db.EmpirePlayerDataState.OnUpdate += EmpirePlayerDataState_OnUpdate;
                SpacetimeService.conn.Db.EmpirePlayerDataState.OnDelete += EmpirePlayerDataState_OnDelete;
                SpacetimeService.global.Db.EmpireNodeSiegeState.OnInsert += EmpireNodeSiegeState_OnInsert;
                SpacetimeService.global.Db.EmpireNodeSiegeState.OnDelete += EmpireNodeSiegeState_OnDelete;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.EmpirePlayerDataState.OnInsert -= EmpirePlayerDataState_OnInsert;
                SpacetimeService.conn.Db.EmpirePlayerDataState.OnUpdate -= EmpirePlayerDataState_OnUpdate;
                SpacetimeService.conn.Db.EmpirePlayerDataState.OnDelete -= EmpirePlayerDataState_OnDelete;
                SpacetimeService.global.Db.EmpireNodeSiegeState.OnInsert -= EmpireNodeSiegeState_OnInsert;
                SpacetimeService.global.Db.EmpireNodeSiegeState.OnDelete -= EmpireNodeSiegeState_OnDelete;
            }

            void IPropsListener.PropsDidChange()
            {
                SetIsNpcEmpire(EmpireState.Get(Props.empireEntityId)?.OwnerType == EmpireOwnerType.Npc);
                Setup();
            }

            void IPropsListener.PropsWillChange()
            {
            }

            protected override Element Render()
            {
                return VStack.Create(
                    className: "p-4",
                    gap: 3,
                    children: new Children
                    {
                        Energy.Create(
                            entityId: Props.entityId,
                            empireEntityId: Props.empireEntityId),
                        State.isMember
                            ? Element.Null
                            : EmpireCallToAction.Create(
                                entityId: Props.entityId,
                                empireEntityId: Props.empireEntityId,
                                empireName: Props.empireName,
                                playerEmpireEntityId: Props.playerEmpireEntityId,
                                playerSiegeEntityId: Props.playerSiegeEntityId,
                                allowAlignment: true),
                        !State.isNpcEmpire
                            ? SmallButton.Create(
                                action: ViewEmpire,
                                label: "View Empire",
                                type: SmallButton.Type.Primary)
                            : Element.Null,
                    });
            }

            private void ViewEmpire() => OnEmpireInspection?.Invoke(Props.entityId, Props.empireEntityId);

            private void EmpirePlayerDataState_OnUpdate(Spacetime.EventContext context, Spacetime.EmpirePlayerDataState oldRow, Spacetime.EmpirePlayerDataState newRow)
            {
                if (newRow.EntityId != Player.LocalEntityId)
                {
                    return;
                }
                Setup();
            }

            private void EmpirePlayerDataState_OnInsert(Spacetime.EventContext context, Spacetime.EmpirePlayerDataState row)
            {
                if (row.EntityId != Player.LocalEntityId)
                {
                    return;
                }
                Setup();
            }

            private void EmpirePlayerDataState_OnDelete(Spacetime.EventContext context, Spacetime.EmpirePlayerDataState row)
            {
                if (row.EntityId != Player.LocalEntityId)
                {
                    return;
                }
                Setup();
            }

            private void EmpireNodeSiegeState_OnDelete(EventContext context, EmpireNodeSiegeState row)
            {
                if (row.BuildingEntityId != Props.entityId)
                {
                    return;
                }
                Setup();
            }

            private void EmpireNodeSiegeState_OnInsert(EventContext context, EmpireNodeSiegeState row)
            {
                if (row.BuildingEntityId != Props.entityId)
                {
                    return;
                }
                Setup();
            }


            void Setup()
            {
                var isMember = Props.empireEntityId == Props.playerEmpireEntityId;
                SetIsMember(isMember);
            }
        }



        [RishValueType]
        public struct NoSiegeContentProps
        {
            public ulong entityId;
            public ulong empireEntityId;
            public RishString empireName;
            public ulong playerEmpireEntityId;
            public ulong playerSiegeEntityId;
        }

        [RishValueType]
        public struct NoSiegeContentState
        {
            public bool isNpcEmpire;
            public bool isMember;
        }
    }
}