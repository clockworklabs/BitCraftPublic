using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class WatchtowerModal : RishElement<WatchtowerModalProps, WatchtowerModalState>, IMountingListener, IPropsListener
    {
        public static event EmpireInspectionEvent OnEmpireInspection;

        private const int SuppliesId = 2000000;

        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.global.Db.EmpireNodeState.OnUpdate += OnEmpireNodeUpdate;
            SpacetimeService.global.Db.EmpireState.OnUpdate += OnEmpireUpdate;
            SpacetimeService.global.Db.EmpireNodeSiegeState.OnInsert += OnEmpireNodeSiegeInsert;
            SpacetimeService.global.Db.EmpireNodeSiegeState.OnDelete += OnEmpireNodeSiegeDelete;
            SpacetimeService.global.Db.EmpireNodeSiegeState.OnUpdate += OnEmpireNodeSiegeUpdate;
            SpacetimeService.global.Db.EmpirePlayerDataState.OnInsert += OnEmpirePlayerDataStateInsert;
            SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate += OnEmpirePlayerDataStateUpdate;
            SpacetimeService.global.Db.EmpirePlayerDataState.OnDelete += OnEmpirePlayerDataStateDelete;
            SpacetimeService.conn.Db.BuildingNicknameState.OnUpdate += OnBuildingNicknameStateUpdate;
        }

        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.global.Db.EmpireNodeState.OnUpdate -= OnEmpireNodeUpdate;
            SpacetimeService.global.Db.EmpireState.OnUpdate -= OnEmpireUpdate;
            SpacetimeService.global.Db.EmpireNodeSiegeState.OnInsert -= OnEmpireNodeSiegeInsert;
            SpacetimeService.global.Db.EmpireNodeSiegeState.OnDelete -= OnEmpireNodeSiegeDelete;
            SpacetimeService.global.Db.EmpireNodeSiegeState.OnUpdate -= OnEmpireNodeSiegeUpdate;
            SpacetimeService.global.Db.EmpirePlayerDataState.OnInsert -= OnEmpirePlayerDataStateInsert;
            SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate -= OnEmpirePlayerDataStateUpdate;
            SpacetimeService.global.Db.EmpirePlayerDataState.OnDelete -= OnEmpirePlayerDataStateDelete;
            SpacetimeService.conn.Db.BuildingNicknameState.OnUpdate -= OnBuildingNicknameStateUpdate;
        }

        void IPropsListener.PropsDidChange()
        {
            SetEmpireEntityId(Global.EmpireNodeState.Get(Props.entityId)?.EmpireEntityId ?? 0);
            SetEmpireName(Global.EmpireState.Get(State.empireEntityId)?.CensoredName);

            SetupPlayerData(Global.EmpirePlayerDataState.Get(Player.LocalEntityId));

            if (Global.EmpireNodeSiegeState.TryGetActiveDefenderSiege(Props.entityId, out var defenderSiege) && Global.EmpireNodeSiegeState.TryGetActiveAttackerSiege(Props.entityId, out var attackerSiege))
            {
                SetDefenderSiegeEntityId(defenderSiege.EntityId);
                SetAttackerSiegeEntityId(attackerSiege.EntityId);
            }
            else
            {
                SetDefenderSiegeEntityId(0);
                SetAttackerSiegeEntityId(0);
            }

            if (BuildingNicknameState.TryGet(Props.entityId, out var nicknameState))
            {
                SetName(nicknameState.CensoredNickname);
            }
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render() => InteriorModal.Create(
            entityId: Props.entityId,
            title: I18N.DontLocalize(State.name),
            subtitle: I18N.DontLocalize(State.empireName),
            editableTitle: State.playerEmpireEntityId == State.empireEntityId,
            canEditTitle: false,
            onTitleEdited: Sappy.Rename,
            size: Modal.Size.XL,
            positioningKey: "Watchtower",
            content: State.inSiege
                ? SiegeContent.Create(
                    entityId: Props.entityId,
                    side: SiegeSide.Defender,
                    defenderEmpireEntityId: State.empireEntityId,
                    defenderEmpireName: State.empireName,
                    playerEmpireEntityId: State.playerEmpireEntityId,
                    playerSiegeEntityId: State.playerSiegeEntityId,
                    defenderSiegeEntityId: State.defenderSiegeEntityId,
                    attackerSiegeEntityId: State.attackerSiegeEntityId)
                : NoSiegeContent.Create(
                    entityId: Props.entityId,
                    empireEntityId: State.empireEntityId,
                    empireName: State.empireName,
                    playerEmpireEntityId: State.playerEmpireEntityId,
                    playerSiegeEntityId: State.playerSiegeEntityId));

        [SapTarget]
        private void Rename(string v) => RequestManager.Shared.NicknameBuilding(Props.entityId, v);

        private void OnEmpireNodeUpdate(Global.EventContext dbEvent, Global.EmpireNodeState oldValue, Global.EmpireNodeState newValue)
        {
            if (newValue.EntityId != Props.entityId)
            {
                return;
            }

            SetEmpireEntityId(newValue.EmpireEntityId);
            SetEmpireName(Global.EmpireState.Get(State.empireEntityId)?.CensoredName);
        }

        private void OnEmpireUpdate(Global.EventContext dbEvent, Global.EmpireState oldValue, Global.EmpireState newValue)
        {
            if (newValue.EntityId != State.empireEntityId)
            {
                return;
            }

            SetEmpireName(newValue.CensoredName);
        }

        private void OnEmpireNodeSiegeInsert(Global.EventContext dbEvent, Global.EmpireNodeSiegeState insertedValue)
        {
            if (insertedValue.BuildingEntityId != Props.entityId)
            {
                return;
            }

            if (insertedValue.EmpireEntityId == State.playerEmpireEntityId)
            {
                SetPlayerSiegeEntityId(insertedValue.EntityId);
            }

            if (insertedValue.Active && insertedValue.EmpireEntityId == State.empireEntityId)
            {
                SetDefenderSiegeEntityId(insertedValue.EntityId);
            }
        }
        private void OnEmpireNodeSiegeDelete(Global.EventContext dbEvent, Global.EmpireNodeSiegeState deletedValue)
        {
            if (deletedValue.EntityId == State.playerSiegeEntityId)
            {
                SetPlayerSiegeEntityId(0);
            }

            if (deletedValue.EntityId == State.defenderSiegeEntityId || deletedValue.EntityId == State.attackerSiegeEntityId)
            {
                SetDefenderSiegeEntityId(0);
                SetAttackerSiegeEntityId(0);
            }
        }

        private void OnEmpireNodeSiegeUpdate(Global.EventContext dbEvent, Global.EmpireNodeSiegeState oldValue, Global.EmpireNodeSiegeState newValue)
        {
            if (newValue.BuildingEntityId != Props.entityId || oldValue.Active || !newValue.Active || newValue.EmpireEntityId == State.empireEntityId)
            {
                return;
            }

            SetAttackerSiegeEntityId(newValue.EntityId);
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

        private void OnBuildingNicknameStateUpdate(EventContext dbEvent, BuildingNicknameState oldValue, BuildingNicknameState newValue)
        {
            if (newValue.EntityId == Props.entityId)
            {
                SetName(newValue.CensoredNickname);
            }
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
                SetPlayerSiegeEntityId(Global.EmpireNodeSiegeState.Get(Props.entityId, empireId)?.EntityId ?? 0);
            }
        }
    }

    [RishValueType]
    public struct WatchtowerModalProps
    {
        public ulong entityId;
    }

    [RishValueType]
    public struct WatchtowerModalState
    {
        public ulong empireEntityId;
        public RishString name;
        public RishString empireName;
        public ulong defenderSiegeEntityId;
        public ulong attackerSiegeEntityId;
        public ulong playerEmpireEntityId;
        public ulong playerSiegeEntityId;

        public bool inSiege => defenderSiegeEntityId > 0 && attackerSiegeEntityId > 0;
    }
}