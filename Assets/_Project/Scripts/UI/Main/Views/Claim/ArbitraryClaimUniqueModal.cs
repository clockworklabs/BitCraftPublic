using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class ArbitraryClaimUniqueModal : RishElement<ArbitraryClaimUniqueModalProps, ArbitraryClaimUniqueModalState>, IMountingListener, IPropsListener
    {
        private ulong _claimEntityId;
        private ulong ClaimEntityId
        {
            set
            {
                if (_claimEntityId == value) return;

                _claimEntityId = value;

                if (value > 0)
                {
                    Setup(Global.ClaimState.Get(value));
                    ClaimSubscription = SpacetimeService.global.SubscriptionBuilder().Subscribe(new[]
                    {
                        $"SELECT * FROM claim_state WHERE entity_id = {value}"
                    });
                }
                else
                {
                    ClaimSubscription = null;
                }
            }
        }
        private Global.SubscriptionHandle _claimSubscription;
        private Global.SubscriptionHandle ClaimSubscription
        {
            set
            {
                if (_claimSubscription == value) return;
                _claimSubscription?.Unsubscribe();
                _claimSubscription = value;
            }
        }
        private ulong _locationEntityId;
        private ulong LocationEntityId
        {
            get => _locationEntityId;
            set
            {
                if (_locationEntityId == value) return;

                _locationEntityId = value;

                if (value > 0)
                {
                    Setup(LocationState.Get(value));
                    LocationSubscription = SpacetimeService.conn.SubscriptionBuilder().Subscribe(new[] // TODO: This should use global module
                    {
                        $"SELECT * FROM location_state WHERE entity_id = {value}"
                    });
                }
                else
                {
                    LocationSubscription = null;
                }
            }
        }
        private SubscriptionHandle _locationSubscription;
        private SubscriptionHandle LocationSubscription
        {
            set
            {
                if (_locationSubscription == value) return;
                _locationSubscription?.Unsubscribe();
                _locationSubscription = value;
            }
        }

        void IMountingListener.ElementDidMount()
        {
            CameraController.Instance.OnMap += OnMapChange;
            SpacetimeService.global.Db.ClaimState.OnInsert += ClaimState_OnInsert;
            SpacetimeService.global.Db.ClaimState.OnUpdate += ClaimState_OnUpdate;
            SpacetimeService.global.Db.ClaimState.OnDelete += ClaimState_OnDelete;
            SpacetimeService.conn.Db.LocationState.OnInsert += LocationState_OnInsert;
            SpacetimeService.conn.Db.LocationState.OnDelete += LocationState_OnDelete;
        }
        void IMountingListener.ElementWillUnmount()
        {
            CameraController.Instance.OnMap -= OnMapChange;
            SpacetimeService.global.Db.ClaimState.OnInsert -= ClaimState_OnInsert;
            SpacetimeService.global.Db.ClaimState.OnUpdate -= ClaimState_OnUpdate;
            SpacetimeService.global.Db.ClaimState.OnDelete -= ClaimState_OnDelete;
            SpacetimeService.conn.Db.LocationState.OnInsert -= LocationState_OnInsert;
            SpacetimeService.conn.Db.LocationState.OnDelete -= LocationState_OnDelete;

            LocationEntityId = 0;
            ClaimEntityId = 0;
        }

        void IPropsListener.PropsDidChange()
        {
            if (Props.entityId <= 0) return;

            ClaimEntityId = Props.entityId;
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render()
        {
            if (Props.entityId <= 0) return Element.Null;

            return UniqueModal.Create(
                type: ModalType.ArbitraryClaim,
                size: Modal.Size.XXL,
                title: State.name.IsEmpty ? "Claim" : State.name,
                overlay: State.overlay,
                content: ClaimModalView.Create(
                    claimEntityId: Props.entityId,
                    buildingEntityId: 0,
                    onOverlay: Sappy.SetOverlay),
                hyperlink: Hyperlinks.CreateClaimHyperlink(Props.entityId),
                hexTile: State.hexTile);
        }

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

        private void OnMapChange(bool v)
        {
            UIState.Close(ModalType.ArbitraryClaim);
        }

        private void ClaimState_OnInsert(Global.EventContext context, Global.ClaimState row)
        {
            if (row.EntityId != Props.entityId) return;
            Setup(row);
        }
        private void ClaimState_OnDelete(Global.EventContext context, Global.ClaimState row)
        {
            if (row.EntityId != Props.entityId) return;
            Setup((Global.ClaimState)null);
            UIState.Close(ModalType.ArbitraryClaim);
        }
        private void ClaimState_OnUpdate(Global.EventContext context, Global.ClaimState oldRow, Global.ClaimState newRow)
        {
            if (newRow.EntityId != Props.entityId) return;
            Setup(newRow);
        }

        private void LocationState_OnInsert(EventContext context, LocationState row)
        {
            if (row.EntityId != LocationEntityId) return;
            Setup(row);
        }
        private void LocationState_OnDelete(EventContext context, LocationState row)
        {
            if (row.EntityId != LocationEntityId) return;
            Setup((LocationState)null);
        }

        private void Setup(Global.ClaimState state)
        {
            SetName(state?.CensoredName);
            LocationEntityId = state?.OwnerBuildingEntityId ?? 0;
        }
        private void Setup(LocationState state) => SetHexTile(state?.SmallHexTileCoordinates.ParentLargeTile);
    }

    [RishValueType]
    public struct ArbitraryClaimUniqueModalProps
    {
        public ulong entityId;
    }

    [RishValueType]
    public struct ArbitraryClaimUniqueModalState
    {
        public RishList<ModalOverlay> overlay;
        public RishString name;
        public LargeHexTile? hexTile;
    }
}