using System.Linq;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class ShopModal : RishElement<ShopModalProps, ShopModalState>, IMountingListener, IPropsListener<ShopModalProps>
    {
        public enum ShopType { BarterStall, TradingPost, Deployable }

        void IMountingListener.ElementDidMount()
        {
            UIState.OnFocusedInventoriesChanged += Sappy.UIState_OnFocusedInventoriesChanged;
        }

        void IMountingListener.ElementWillUnmount()
        {
            UIState.OnFocusedInventoriesChanged -= Sappy.UIState_OnFocusedInventoriesChanged;

            UIState.UnfocusInventory(State.inventoryEntityId);
        }

        void IPropsListener<ShopModalProps>.PropsDidChange(ShopModalProps? prev)
        {
            var needsSetup = !prev.HasValue || prev.Value.entityId != Props.entityId || prev.Value.type != Props.type;

            switch (Props.type)
            {
                case ShopType.BarterStall:
                    SpacetimeService.conn.Db.BuildingState.OnUpdate += OnBuildingStateUpdate;
                    SpacetimeService.conn.Db.BuildingNicknameState.OnInsert += BuildingNicknameState_OnInsert;
                    SpacetimeService.conn.Db.BuildingNicknameState.OnUpdate += OnBuildingNicknameStateUpdate;
                    SpacetimeService.conn.Db.BarterStallState.OnUpdate += OnBarterStallUpdate;
                    SpacetimeService.conn.Db.ClaimLocalState.OnUpdate += ClaimLocalState_OnUpdate;
                    SpacetimeService.conn.Db.ClaimLocalState.OnDelete += ClaimLocalState_OnDelete;

                    if (needsSetup)
                    {
                        Setup(BuildingState.Get(Props.entityId));
                        Setup(BuildingNicknameState.Get(Props.entityId));
                        Setup(BarterStallState.Get(Props.entityId));
                        Setup(InventoryState.GetByOwner(Props.entityId));
                    }
                    break;
                case ShopType.TradingPost:
                    if (needsSetup)
                    {
                        Setup(BuildingState.Get(Props.entityId));
                        Setup(BuildingNicknameState.Get(Props.entityId));
                    }
                    break;
                case ShopType.Deployable:
                    SpacetimeService.conn.Db.DeployableStateV2.OnUpdate += OnDeployableUpdate;
                    SpacetimeService.conn.Db.BarterStallState.OnUpdate += OnBarterStallUpdate;

                    if (needsSetup)
                    {
                        Setup(DeployableStateV2.Get(Props.entityId));
                        Setup(BarterStallState.Get(Props.entityId));
                        Setup(InventoryState.GetByOwner(Props.entityId));
                    }
                    break;
            }
        }

        void IPropsListener<ShopModalProps>.PropsWillChange()
        {
            switch (Props.type)
            {
                case ShopType.BarterStall:
                    SpacetimeService.conn.Db.BuildingState.OnUpdate -= OnBuildingStateUpdate;
                    SpacetimeService.conn.Db.BuildingNicknameState.OnInsert -= BuildingNicknameState_OnInsert;
                    SpacetimeService.conn.Db.BuildingNicknameState.OnUpdate -= OnBuildingNicknameStateUpdate;
                    SpacetimeService.conn.Db.BarterStallState.OnUpdate -= OnBarterStallUpdate;
                    SpacetimeService.conn.Db.ClaimLocalState.OnUpdate -= ClaimLocalState_OnUpdate;
                    SpacetimeService.conn.Db.ClaimLocalState.OnDelete -= ClaimLocalState_OnDelete;
                    break;
                case ShopType.Deployable:
                    SpacetimeService.conn.Db.DeployableStateV2.OnUpdate -= OnDeployableUpdate;
                    SpacetimeService.conn.Db.BarterStallState.OnUpdate -= OnBarterStallUpdate;
                    break;
            }
        }

        protected override Element Render() => InteriorModal.Create(
            entityId: Props.entityId,
            size: Modal.Size.XL,
            title: State.title,
            subtitle: "Shop",
            isFocusedInventory: State.isFocused,
            onFocus: Sappy.OnModalFocus,
            editableTitle: Props.type == ShopType.BarterStall && !State.isTravelerShop,
            canEditTitle: State.canEditTitle,
            onTitleEdited: Rename,
            content: Props.isOwner
                ? SellerView.Create(
                    shopEntityId: Props.entityId,
                    marketModeEnabled: Props.forceMarketMode || State.marketModeEnabled,
                    onOverlay: SetOverlay)
                : BuyerView.Create(
                    shopEntityId: Props.entityId,
                    treasury: State.treasury,
                    marketModeEnabled: Props.forceMarketMode || State.marketModeEnabled,
                    isTravelerShop: State.isTravelerShop,
                    onOverlay: SetOverlay),
            overlay: State.overlay);

        private void Rename(string value) => RequestManager.Shared.NicknameBuilding(Props.entityId, value);

        private void OnBuildingStateUpdate(EventContext dbEvent, BuildingState oldValue, BuildingState newValue)
        {
            if (newValue.EntityId != Props.entityId) return;

            Setup(newValue);
        }

        private void BuildingNicknameState_OnInsert(EventContext context, BuildingNicknameState row)
        {
            if (row.EntityId != Props.entityId) return;

            Setup(row);
        }

        private void OnBuildingNicknameStateUpdate(EventContext dbEvent, BuildingNicknameState oldValue, BuildingNicknameState newValue)
        {
            if (newValue.EntityId != Props.entityId) return;

            Setup(newValue);
        }

        private void OnBarterStallUpdate(EventContext dbEvent, BarterStallState oldValue, BarterStallState newValue)
        {
            if (newValue.EntityId != Props.entityId) return;

            Setup(newValue);
        }

        private void OnDeployableUpdate(EventContext dbEvent, DeployableStateV2 oldValue, DeployableStateV2 newValue)
        {
            if (newValue.EntityId != Props.entityId) return;

            //prevent shop modal sticking around when deployable becomes hidden
            if (newValue.Hidden)
            {
                UIState.CloseInterior(Props.entityId);
                return;
            }
            Setup(newValue);
        }

        private void ClaimLocalState_OnUpdate(EventContext dbEvent, ClaimLocalState oldValue, ClaimLocalState newValue)
        {
            if (!BuildingState.TryGet(Props.entityId, out var buildingState) ||
                buildingState.ClaimEntityId != newValue.EntityId) return;

            SetTreasury(newValue.Treasury);
            SetCanEditTitle(ClaimState.CanInteractWithBuilding(buildingState, ClaimPermission.Build));
        }

        private void ClaimLocalState_OnDelete(EventContext dbEvent, ClaimLocalState deletedValue)
        {
            SetTreasury(0);
        }


        private void Setup(BuildingState state)
        {
            SetIsTravelerShop(SpacetimeService.conn.Db.NpcState.BuildingEntityId.Filter(Props.entityId).Any());

            SetCanEditTitle(ClaimState.CanInteractWithBuilding(state, ClaimPermission.Build));

            SetTreasury(ClaimLocalState.Get(state.ClaimEntityId)?.Treasury ?? 0);
        }
        private void Setup(BuildingNicknameState state)
        {
            string title;
            if (Props.type == ShopType.TradingPost)
            {
                title = SpacetimeService.conn.Db.NpcState.Iter().FirstOrDefault(npc => npc.BuildingEntityId == Props.entityId)?.Name;
            }
            else
            {
                title = !string.IsNullOrEmpty(state?.CensoredNickname)
                    ? I18N.DontLocalize(state.CensoredNickname)
                    : BuildingDesc.Get(BuildingState.Get(Props.entityId)?.BuildingDescriptionId ?? 0)?.Name;
            }
            SetTitle(title);
        }
        private void Setup(DeployableStateV2 state) => SetTitle(string.IsNullOrEmpty(state?.CensoredNickname) ? DeployableDesc.Get(state?.DeployableDescriptionId ?? 0)?.Name : I18N.DontLocalize(state.CensoredNickname));
        private void Setup(BarterStallState state) => SetMarketModeEnabled(state?.MarketModeEnabled ?? false);
        private void Setup(InventoryState state) => SetInventoryEntityId(state?.EntityId ?? 0);

        [SapTarget]
        private void OnModalFocus() => UIState.FocusInventory(State.inventoryEntityId);

        [SapTarget]
        private void UIState_OnFocusedInventoriesChanged() => SetIsFocused(UIState.IsFocusedInventory(State.inventoryEntityId));
    }

    [RishValueType]
    public struct ShopModalProps
    {
        public ShopModal.ShopType type;
        public bool isOwner;
        public bool forceMarketMode;
        public ulong entityId;
    }

    [RishValueType]
    public struct ShopModalState
    {
        public RishString title;
        public ModalOverlay overlay;
        public bool marketModeEnabled;
        public bool isTravelerShop;
        public bool canEditTitle;
        public uint treasury;
        public ulong inventoryEntityId;
        public bool isFocused;
    }
}