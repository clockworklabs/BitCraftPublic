using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class WaystoneModal : RishElement<WaystoneModalProps, WaystoneModalState>, IMountingListener, IPropsListener
    {
        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.BuildingNicknameState.OnInsert += OnBuildingNicknameInsert;
            SpacetimeService.conn.Db.BuildingNicknameState.OnUpdate += OnBuildingNicknameUpdate;
            SpacetimeService.conn.Db.BuildingState.OnUpdate += OnBuildingUpdate;
            SpacetimeService.conn.Db.ClaimState.OnUpdate += OnClaimUpdate;
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.BuildingNicknameState.OnInsert -= OnBuildingNicknameInsert;
            SpacetimeService.conn.Db.BuildingNicknameState.OnUpdate -= OnBuildingNicknameUpdate;
            SpacetimeService.conn.Db.BuildingState.OnUpdate -= OnBuildingUpdate;
            SpacetimeService.conn.Db.ClaimState.OnUpdate -= OnClaimUpdate;
        }

        void IPropsListener.PropsDidChange()
        {
            Setup(BuildingState.Get(Props.entityId));
            Setup(BuildingNicknameState.Get(Props.entityId));
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render() => InteriorModal.Create(
            entityId: Props.entityId,
            size: Modal.Size.LG,
            title: State.name,
            overlay: State.overlay,
            positioningKey: "Waystone",
            content: Content.Create(entityId: Props.entityId, onOverlay: OnOverlay));

        private void OnOverlay(Element content) => SetOverlay(new ModalOverlay
        {
            border = 2,
            content = content,
            padding = 5
        });

        private void OnBuildingNicknameInsert(EventContext context, BuildingNicknameState row)
        {
            if (row.EntityId != Props.entityId) return;

            Setup(row);
        }
        private void OnBuildingNicknameUpdate(EventContext update, BuildingNicknameState oldValue, BuildingNicknameState newValue)
        {
            if (newValue.EntityId != Props.entityId) return;

            Setup(newValue);
        }

        private void OnBuildingUpdate(EventContext update, BuildingState oldValue, BuildingState newValue)
        {
            if (newValue.EntityId != Props.entityId) return;

            Setup(newValue);
        }

        private void OnClaimUpdate(EventContext update, ClaimState oldValue, ClaimState newValue)
        {
            if (newValue.EntityId != State.claimEntityId) return;

            Setup(newValue);
        }

        private void Setup(BuildingNicknameState state) => SetBuildingNickname(state?.CensoredNickname);

        private void Setup(BuildingState state)
        {
            SetClaimEntityId(state?.ClaimEntityId ?? 0);
            SetBuildingName(BuildingDesc.Get(state?.BuildingDescriptionId ?? 0)?.Name);
        }
        private void Setup(ClaimState state) => SetClaimName(state?.CensoredName);

        private string GetName(BuildingNicknameState nicknameState)
        {
            var buildingState = BuildingState.Get(Props.entityId);
            var claimName = ClaimState.TryGet(buildingState.ClaimEntityId, out var claim) ? $"{{0}}'s |~{I18N.DontLocalize(claim.CensoredName)}" : string.Empty;
            var wayStoneName = !string.IsNullOrWhiteSpace(nicknameState?.CensoredNickname) ? I18N.DontLocalize(nicknameState.CensoredNickname) : BuildingDesc.Get(buildingState.BuildingDescriptionId).Name;

            return $"{{0}} {{1}}|~{claimName}|~{wayStoneName}";
        }

        private void SetClaimEntityId(ulong value)
        {
            if (State.claimEntityId == value) return;

            RishSetClaimEntityId(value);

            Setup(ClaimState.Get(value));
        }
    }

    [RishValueType]
    public struct WaystoneModalProps
    {
        public ulong entityId;
    }

    [RishValueType]
    public struct WaystoneModalState
    {
        public RishString buildingName;
        public RishString buildingNickname;
        public ulong claimEntityId;
        public RishString claimName;
        public ModalOverlay overlay;

        public RishString name => $"{{0}} WAYSTONE|~{I18N.DontLocalize(claimName)}";
    }
}