using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class WatchtowerModal
    {
        public partial class SiegeEngineModal : RishElement<SiegeEngineModalProps, SiegeEngineModalState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.global.Db.EmpireState.OnUpdate += OnEmpireUpdate;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnInsert += OnEmpirePlayerDataStateInsert;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate += OnEmpirePlayerDataStateUpdate;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnDelete += OnEmpirePlayerDataStateDelete;
                SpacetimeService.conn.Db.DeployableStateV2.OnUpdate += OnDeployableStateUpdate;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.global.Db.EmpireState.OnUpdate -= OnEmpireUpdate;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnInsert -= OnEmpirePlayerDataStateInsert;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate -= OnEmpirePlayerDataStateUpdate;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnDelete -= OnEmpirePlayerDataStateDelete;
                SpacetimeService.conn.Db.DeployableStateV2.OnUpdate -= OnDeployableStateUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                SetWatchtowerEntityId(Global.EmpireSiegeEngineState.Get(Props.entityId)?.BuildingEntityId ?? 0);

                SetupPlayerData(Global.EmpirePlayerDataState.Get(Player.LocalEntityId));

                if (Global.EmpireNodeSiegeState.TryGetActiveDefenderSiege(State.watchtowerEntityId, out var defenderSiege) && Global.EmpireNodeSiegeState.TryGetActiveAttackerSiege(State.watchtowerEntityId, out var attackerSiege))
                {
                    SetDefenderSiegeEntityId(defenderSiege.EntityId);
                    SetAttackerSiegeEntityId(attackerSiege.EntityId);

                    SetDefenderEmpireEntityId(defenderSiege.EmpireEntityId);
                    SetDefenderEmpireName(Global.EmpireState.Get(State.defenderEmpireEntityId)?.CensoredName);

                    SetAttackerEmpireEntityId(attackerSiege.EmpireEntityId);
                    SetAttackerEmpireName(Global.EmpireState.Get(State.attackerEmpireEntityId)?.CensoredName);
                }
                else
                {
                    SetDefenderSiegeEntityId(0);
                    SetAttackerSiegeEntityId(0);

                    SetDefenderEmpireEntityId(0);
                    SetDefenderEmpireName(default(RishString));

                    SetAttackerEmpireEntityId(0);
                    SetAttackerEmpireName(default(RishString));
                }

                if (DeployableStateV2.TryGet(Props.entityId, out var deployableState))
                {
                    SetName(deployableState.CensoredNickname);
                }
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => InteriorModal.Create(
                entityId: Props.entityId,
                title: State.name.IsEmpty ? "Siege Engine" : I18N.DontLocalize(State.name),
                subtitle: I18N.DontLocalize(State.attackerEmpireName),
                editableTitle: false,
                onTitleEdited: Rename,
                size: Modal.Size.XL,
                content: SiegeContent.Create(
                    entityId: State.watchtowerEntityId,
                    side: SiegeSide.Attacker,
                    defenderEmpireEntityId: State.defenderEmpireEntityId,
                    defenderEmpireName: State.defenderEmpireName,
                    playerEmpireEntityId: State.playerEmpireEntityId,
                    playerSiegeEntityId: State.playerSiegeEntityId,
                    defenderSiegeEntityId: State.defenderSiegeEntityId,
                    attackerSiegeEntityId: State.attackerSiegeEntityId));

            private void Rename(string v) => RequestManager.Shared.NicknameBuilding(Props.entityId, v);

            private void OnEmpireUpdate(Global.EventContext dbEvent, Global.EmpireState oldValue, Global.EmpireState newValue)
            {
                if (newValue.EntityId == State.defenderEmpireEntityId)
                {
                    SetDefenderEmpireName(newValue.CensoredName);
                    return;
                }
                if (newValue.EntityId == State.attackerEmpireEntityId)
                {
                    SetAttackerEmpireName(newValue.CensoredName);
                    return;
                }
            }

            private void OnEmpirePlayerDataStateInsert(Global.EventContext dbEvent, Global.EmpirePlayerDataState insertedValue)
            {
                if (insertedValue.EntityId != Player.LocalEntityId)
                {
                    return;
                }

                SetupPlayerData(insertedValue);
            }

            private void OnEmpirePlayerDataStateUpdate(Global.EventContext dbEvent, Global.EmpirePlayerDataState oldValue, Global.EmpirePlayerDataState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId || oldValue.EmpireEntityId == newValue.EmpireEntityId)
                {
                    return;
                }

                SetupPlayerData(newValue);
            }

            private void OnEmpirePlayerDataStateDelete(Global.EventContext dbEvent, Global.EmpirePlayerDataState deletedValue)
            {
                if (deletedValue.EntityId != Player.LocalEntityId)
                {
                    return;
                }

                SetupPlayerData(null);
            }

            private void OnDeployableStateUpdate(EventContext dbEvent, DeployableStateV2 oldValue, DeployableStateV2 newValue)
            {
                if (newValue.EntityId != Props.entityId)
                {
                    return;
                }

                SetName(newValue.CensoredNickname);
            }

            private void SetupPlayerData(Global.EmpirePlayerDataState empirePlayerData)
            {
                if (empirePlayerData == null)
                {
                    SetPlayerEmpireEntityId(0);
                    SetPlayerSiegeEntityId(0);
                    return;
                }

                var empireId = empirePlayerData.EmpireEntityId;

                if (State.playerEmpireEntityId != empireId)
                {
                    SetPlayerEmpireEntityId(empireId);
                    SetPlayerSiegeEntityId(Global.EmpireNodeSiegeState.Get(State.watchtowerEntityId, empireId)?.EntityId ?? 0);
                }
            }
        }

        [RishValueType]
        public struct SiegeEngineModalProps
        {
            public ulong entityId;
        }

        [RishValueType]
        public struct SiegeEngineModalState
        {
            public RishString name;
            public ulong watchtowerEntityId;
            public ulong defenderEmpireEntityId;
            public ulong attackerEmpireEntityId;
            public RishString attackerEmpireName;
            public RishString defenderEmpireName;
            public ulong defenderSiegeEntityId;
            public ulong attackerSiegeEntityId;
            public ulong playerEmpireEntityId;
            public ulong playerSiegeEntityId;
        }
    }
}