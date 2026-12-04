using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class ClaimInteriorModal : RishElement<ClaimInteriorModalProps, ClaimInteriorModalState>, IMountingListener, IPropsListener
    {
        // TODO: These are used in Old UI. We need to remove when we finish the migration.
        public static ulong ActiveClaimTotemEntityId;
        public static System.Action OnActiveClaimTotemChanged;

        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.ClaimState.OnUpdate += ClaimState_OnUpdate;
            SpacetimeService.conn.Db.ClaimMemberState.OnUpdate += ClaimMemberState_OnUpdate;
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.ClaimState.OnUpdate -= ClaimState_OnUpdate;
            SpacetimeService.conn.Db.ClaimMemberState.OnUpdate -= ClaimMemberState_OnUpdate;
        }

        void IPropsListener.PropsDidChange()
        {
            ActiveClaimTotemEntityId = Props.buildingEntityId;
            OnActiveClaimTotemChanged?.Invoke();

            InitState();
        }
        void IPropsListener.PropsWillChange()
        {
            ActiveClaimTotemEntityId = 0;
            OnActiveClaimTotemChanged?.Invoke();
        }

        protected override Element Render() => State.entityId != 0
            ? InteriorModal.Create(
                entityId: Props.buildingEntityId,
                size: Modal.Size.XXL,
                title: I18N.DontLocalize(State.name),
                icon: ModalType.Claims.GetIcon(),
                editableTitle: State.isNameEditable,
                canEditTitle: State.canEditName,
                titleMaxLength: StringUtils.LENGTH_CLAIM_NAME,
                onTitleEdited: Sappy.OnTitleEdited,
                overlay: State.overlay,
                hyperlink: Hyperlinks.CreateClaimHyperlink(State.entityId),
                hexTile: State.hexTile,
                positioningKey: "ClaimInterior",
                content: ClaimModalView.Create(
                    claimEntityId: State.entityId,
                    buildingEntityId: Props.buildingEntityId,
                    onOverlay: Sappy.SetOverlay))
            : Element.Null;

        [SapTarget]
        private void SetOverlay(ModalOverlay value)
        {
            using (ManagedContext.New())
            {
                RishList<ModalOverlay> overlay;
                if (value.IsValid)
                {
                    overlay = new RishList<ModalOverlay> { State.overlay, value };
                }
                else
                {
                    if (State.overlay.Count <= 1)
                    {
                        overlay = RishList<ModalOverlay>.Null;
                    }
                    else
                    {
                        overlay = new RishList<ModalOverlay>();
                        for (int i = 0, n = State.overlay.Count - 1; i < n; i++)
                        {
                            overlay.Add(State.overlay[i]);
                        }
                    }
                }

                SetOverlay(overlay);
            }
        }

        private void InitState()
        {
            var claim = SpacetimeService.conn.Db.ClaimState.OwnerBuildingEntityId.Find(Props.buildingEntityId);
            if (claim == null)
            {
                return;
            }

            SetEntityId(claim.EntityId);
            
            UpdateData(claim);

            UIState.Close(ModalType.Claims);
            UIState.Close(ModalType.ArbitraryClaim);
        }

        [SapTarget]
        private void OnTitleEdited(string claimName) => RequestManager.Shared.RenameClaim(State.entityId, claimName);

        private void ClaimState_OnUpdate(EventContext dbEvent, ClaimState oldValue, ClaimState newValue)
        {
            if (newValue.EntityId == State.entityId)
            {
                SetName(newValue.CensoredName);
                UpdateData(newValue);
            }
        }

        private void ClaimMemberState_OnUpdate(EventContext dbEvent, ClaimMemberState oldValue, ClaimMemberState newValue)
        {
            if (newValue.EntityId == State.entityId)
            {
                UpdateData(ClaimState.Get(newValue.EntityId));
            }
        }

        private void UpdateData(ClaimState claim)
        {
            var perms = claim.GetClaimMemberPermissions(Player.LocalEntityId);
            SetIsNameEditable(perms.HasFlag(ClaimMemberPermissionsCode.Member));
            SetCanEditName(perms.HasFlag(ClaimMemberPermissionsCode.Owner));
            SetName(claim.CensoredName);
            SetHexTile(LocationState.Get(claim.OwnerBuildingEntityId)?.SmallHexTileCoordinates.ParentLargeTile);
        }
    }

    [RishValueType]
    public struct ClaimInteriorModalProps
    {
        public ulong buildingEntityId;
    }

    [RishValueType]
    public struct ClaimInteriorModalState
    {
        public ulong entityId;
        public RishString name;
        public LargeHexTile? hexTile;
        public bool isNameEditable;
        public bool canEditName;
        public RishList<ModalOverlay> overlay;
    }
}