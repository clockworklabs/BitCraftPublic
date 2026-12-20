using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class StorageModal : RishElement<StorageModalProps, StorageModalState>, IMountingListener, IPropsListener
    {
        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.InventoryState.OnInsert += InventoryState_OnInsert;
            SpacetimeService.conn.Db.BuildingState.OnUpdate += OnBuildingStateUpdate;
            SpacetimeService.conn.Db.BuildingNicknameState.OnInsert += BuildingNicknameState_OnInsert;
            SpacetimeService.conn.Db.BuildingNicknameState.OnUpdate += BuildingNicknameState_OnUpdate;
            AbilitySplitStack.OnAction += SplitStackOption_OnAction;
            SpacetimeService.conn.Db.ClaimState.OnUpdate += ClaimState_OnUpdate;
            SpacetimeService.conn.Db.ClaimMemberState.OnInsert += ClaimMemberState_OnInsert;
            SpacetimeService.conn.Db.ClaimMemberState.OnUpdate += ClaimMemberState_OnUpdate;
            SpacetimeService.conn.Db.ClaimMemberState.OnDelete += ClaimMemberState_OnDelete;
            UIState.OnFocusedInventoriesChanged += Sappy.UIState_OnFocusedInventoriesChanged;
        }

        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.InventoryState.OnInsert -= InventoryState_OnInsert;
            SpacetimeService.conn.Db.BuildingState.OnUpdate -= OnBuildingStateUpdate;
            SpacetimeService.conn.Db.BuildingNicknameState.OnInsert -= BuildingNicknameState_OnInsert;
            SpacetimeService.conn.Db.BuildingNicknameState.OnUpdate -= BuildingNicknameState_OnUpdate;
            AbilitySplitStack.OnAction -= SplitStackOption_OnAction;
            SpacetimeService.conn.Db.ClaimState.OnUpdate -= ClaimState_OnUpdate;
            SpacetimeService.conn.Db.ClaimMemberState.OnInsert -= ClaimMemberState_OnInsert;
            SpacetimeService.conn.Db.ClaimMemberState.OnUpdate -= ClaimMemberState_OnUpdate;
            SpacetimeService.conn.Db.ClaimMemberState.OnDelete -= ClaimMemberState_OnDelete;
            UIState.OnFocusedInventoriesChanged -= Sappy.UIState_OnFocusedInventoriesChanged;

            UIState.UnfocusInventory(State.inventoryEntityId);
        }

        void IPropsListener.PropsDidChange()
        {
            UIState.OpenDependency(ModalType.Inventory, Props.entityId);

            Setup(BuildingState.Get(Props.entityId));
            SetNickname(BuildingNicknameState.Get(Props.entityId)?.CensoredNickname);
        }

        void IPropsListener.PropsWillChange() { }

        protected override Element Render()
        {
            if (!State.pockets.IsValid || !BuildingDesc.TryGet(State.buildingId, out var buildingDesc))
            {
                return Element.Null;
            }

            var isEditable = !Props.isPersonal;
            var title = State.nickname.IsEmpty ? buildingDesc.Name : Internationalization.I18N.DontLocalize(State.nickname);
            var subtitle = isEditable ? $"{{0}} {{1}}|~{TierFormat.LongName(buildingDesc.Level)}|~{buildingDesc.Name}" : string.Empty;

            var storage = VStack.Create(
                gap: 2,
                children: new Children
                {
                    Grid.Create(gap: 1, children: State.pockets),
                    HStack.Create(
                        gap: 1,
                        children: new Children
                        {
                            State.pockets.Count >= 2 ? SmallButton.Create(className: "flex-basis-50", action: Sort, label: "Sort") : Element.Null,
                            SmallButton.Create(className: "flex-basis-50", label: "Transfer", action: Sappy.Transfer),
                        }
                    )
                });

            var isBank = buildingDesc.HasCategory(BuildingCategory.Bank) || buildingDesc.HasCategory(BuildingCategory.RegionalBank);

            Element content;
            if (SpacetimeService.conn.Db.InventoryState.EntityId.Find(State.inventoryEntityId)?.PlayerOwnerEntityId > 0)
            {
                content = storage; //Hide logs tab from banks
            }
            else
            {
                isBank = false;
                content = SmallTabsAutoNavigator.Create(
                    context: UIContext.Modal,
                    gap: 3,
                    tabs: new RishList<SmallTab>()
                    {
                        new SmallTab
                        {
                            title = "Storage",
                            content = storage
                        },
                        new SmallTab
                        {
                            title = "Logs",
                            content = StorageLogList.Create(entityId: Props.entityId)
                        },
                    });
            }

            return InteriorModal.Create(
                entityId: Props.entityId,
                size: State.modalSize,
                title: title,
                subtitle: subtitle,
                isFocusedInventory: State.isFocused,
                onFocus: Sappy.OnModalFocus,
                editableTitle: isEditable,
                canEditTitle: State.canEditTitle,
                onTitleEdited: Rename,
                content: content,
                positioningKey: isBank ? "Bank" : null,
                overlay: State.splitPocket.HasValue
                    ? new ModalOverlay
                    {
                        border = RTLDetails.Simple(),
                        content = InventorySplitStackInsetOverlay.Create(
                            pocket: State.splitPocket.Value,
                            closeAction: ClearSplitPocket),
                        minHeight = 714
                    }
                    : Element.Null);
        }

        private void Sort() => SpacetimeService.conn.Reducers.InventorySort(State.inventoryEntityId);

        [SapTarget]
        private void Transfer() => InventoryState.TransferAll(InventoryState.Get(State.inventoryEntityId), UIState.GetFocusedInventories().FirstOrDefault(x => x != State.inventoryEntityId));

        private void Rename(string v) => RequestManager.Shared.NicknameBuilding(Props.entityId, v);


        private void InventoryState_OnInsert(EventContext dbEvent, InventoryState insertedValue)
        {
            var ownerId = BuildingDesc.Get(State.buildingId).HasCategory(BuildingCategory.RegionalBank) ? 0 : Props.entityId;

            if (Props.isPersonal && !State.pockets.IsValid &&
                insertedValue.OwnerEntityId == ownerId &&
                insertedValue.PlayerOwnerEntityId == Player.LocalEntityId)
            {
                SetInventoryEntityId(insertedValue.EntityId);
                SetupPockets(insertedValue);
            }
        }

        private void OnBuildingStateUpdate(EventContext dbEvent, BuildingState oldValue, BuildingState newValue)
        {
            if (newValue.EntityId != Props.entityId)
            {
                return;
            }

            SetCanEditTitle(ClaimState.CanInteractWithBuilding(newValue,
                                                               ClaimPermission.Build));
        }

        private void BuildingNicknameState_OnInsert(EventContext context, BuildingNicknameState row)
        {
            if (row.EntityId == Props.entityId)
            {
                SetNickname(row.CensoredNickname);
            }
        }

        private void BuildingNicknameState_OnUpdate(EventContext context, BuildingNicknameState oldRow, BuildingNicknameState newRow)
        {
            if (newRow.EntityId == Props.entityId)
            {
                SetNickname(newRow.CensoredNickname);
            }
        }

        private void ClaimState_OnUpdate(EventContext dbEvent, ClaimState oldValue, ClaimState newValue)
        {
            if (!BuildingState.TryGet(Props.entityId, out var buildingState) ||
                buildingState.ClaimEntityId != newValue.EntityId) return;
            SetCanEditTitle(ClaimState.CanInteractWithBuilding(buildingState, ClaimPermission.Build));
        }

        private void ClaimMemberState_OnInsert(EventContext context, ClaimMemberState row)
        {
            if (row.PlayerEntityId != Player.LocalEntityId || !BuildingState.TryGet(Props.entityId, out var buildingState) ||
                buildingState.ClaimEntityId != row.ClaimEntityId) return;
            SetCanEditTitle(ClaimState.CanInteractWithBuilding(buildingState, ClaimPermission.Build));
        }

        private void ClaimMemberState_OnUpdate(EventContext context, ClaimMemberState oldRow, ClaimMemberState newRow)
        {
            if (newRow.PlayerEntityId != Player.LocalEntityId || !BuildingState.TryGet(Props.entityId, out var buildingState) ||
                buildingState.ClaimEntityId != newRow.ClaimEntityId) return;
            SetCanEditTitle(ClaimState.CanInteractWithBuilding(buildingState, ClaimPermission.Build));
        }

        private void ClaimMemberState_OnDelete(EventContext context, ClaimMemberState row)
        {
            if (row.PlayerEntityId != Player.LocalEntityId || !BuildingState.TryGet(Props.entityId, out var buildingState) ||
                buildingState.ClaimEntityId != row.ClaimEntityId) return;
            SetCanEditTitle(ClaimState.CanInteractWithBuilding(buildingState, ClaimPermission.Build));
        }

        private void Setup(BuildingState buildingState)
        {
            if (buildingState == null)
            {
                return;
            }

            SetBuildingId(buildingState.BuildingDescriptionId);
            SetCanEditTitle(ClaimState.CanInteractWithBuilding(buildingState,
                                                               ClaimPermission.Build));

            var ownerEntityId = BuildingDesc.Get(buildingState.BuildingDescriptionId).HasCategory(BuildingCategory.RegionalBank) ? 0 : Props.entityId;
            var inventory = InventoryState.GetByOwner(ownerEntityId, 0, Props.isPersonal ? Player.LocalEntityId : 0);
            if (inventory != null)
            {
                SetInventoryEntityId(inventory.EntityId);
                SetupPockets(inventory);
            }
            else if (Props.isPersonal)
            {
                RequestManager.Shared.InventoryCreatePersonal(Props.entityId);
            }
        }

        private void SetupPockets(InventoryState inventory)
        {
            var inventoryPockets = inventory.Pockets;

            using (ManagedContext.New())
            {
                var pockets = new Children();
                for (int i = 0, n = inventoryPockets.Count; i < n; i++)
                {
                    pockets.Add(StoragePocket.Create(
                                    key: (ulong)i,
                                    inventoryEntityId: inventory.EntityId,
                                    ownerId: inventory.OwnerEntityId,
                                    index: i));
                }

                var isCargo = inventory.GetCargoPockets()?.Count > 0;

                SetPockets(pockets);
                SetModalSize(StorageUtils.GetModalSize(pockets.Count, isCargo));
            }
        }

        private void ClearSplitPocket() => SetSplitPocket(null);

        private void SplitStackOption_OnAction(UIPocketKey pocketKey)
        {
            if (pocketKey.ownerId == Props.entityId)
            {
                SetSplitPocket(pocketKey);
            }
        }

        [SapTarget]
        private void OnModalFocus() => UIState.FocusInventory(State.inventoryEntityId);

        [SapTarget]
        private void UIState_OnFocusedInventoriesChanged() => SetIsFocused(UIState.IsFocusedInventory(State.inventoryEntityId));
    }

    [RishValueType]
    public struct StorageModalProps
    {
        public ulong entityId;
        public bool isPersonal;
    }

    [RishValueType]
    public struct StorageModalState
    {
        public ulong inventoryEntityId;
        public int buildingId;
        public RishString nickname;
        public Children pockets;
        public Modal.Size modalSize;
        public UIPocketKey? splitPocket;
        public bool canEditTitle;
        public bool isFocused;
    }
}