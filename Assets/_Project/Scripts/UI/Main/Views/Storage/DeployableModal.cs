using System.Linq;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class DeployableModal : RishElement<DeployableModalProps, DeployableModalState>, IMountingListener, IPropsListener
    {
        void IMountingListener.ElementDidMount()
        {
            AbilitySplitStack.OnAction += SplitStackOption_OnAction;
            UIState.OnFocusedInventoriesChanged += Sappy.UIState_OnFocusedInventoriesChanged;
        }

        void IMountingListener.ElementWillUnmount()
        {
            AbilitySplitStack.OnAction -= SplitStackOption_OnAction;
            UIState.OnFocusedInventoriesChanged -= Sappy.UIState_OnFocusedInventoriesChanged;

            UIState.UnfocusInventory(State.inventoryEntityId);
        }

        void IPropsListener.PropsDidChange()
        {
            UIState.OpenDependency(ModalType.Inventory, Props.entityId);

            Setup(DeployableStateV2.Get(Props.entityId));
        }

        void IPropsListener.PropsWillChange() { }

        protected override Element Render()
        {
            if (!DeployableDesc.TryGet(State.descriptionId, out var deployableDesc))
            {
                throw new UnityException("Not deployable");
            }

            var title = deployableDesc.Name;
            var parameters = ParametersDesc.Values;

            return InteriorModal.Create(
                entityId: Props.entityId,
                disabled: State.disabled,
                size: State.modalSize,
                title: title,
                subtitle: I18N.DontLocalize(State.username),
                isFocusedInventory: State.isFocused,
                onFocus: Sappy.OnModalFocus,
                content: VStack.Create(
                    gap: 2,
                    children: new Children
                    {
                        Grid.Create(gap: 1, children: State.pockets),
                        HStack.Create(
                            gap: 1,
                            children: new Children
                            {
                                State.pockets.Count >= 2
                                    ? SmallButton.Create(className: "flex-basis-50", action: Sappy.Sort, label: "Sort", disabled: State.disabled)
                                    : Element.Null,
                                SmallButton.Create(className: "flex-basis-50", action: Sappy.Transfer, label: "Transfer", disabled: State.disabled),
                            }
                        )
                    }),
                overlay: State.splitPocket.HasValue
                    ? new ModalOverlay
                    {
                        border = RTLDetails.Simple(),
                        content = InventorySplitStackInsetOverlay.Create(
                            pocket: State.splitPocket.Value,
                            closeAction: Sappy.ClearSplitPocket),
                        minHeight = 714
                    }
                    : Element.Null,
                stayOpenWhenFar: true,
                maxDistance: Mathf.Min(parameters.DepositToDeployablesRange, parameters.WithdrawFromDeployablesRange),
                onPlayerProximityChanged: Sappy.OnPlayerProximityChanged);
        }

        [SapTarget]
        private void Sort() => SpacetimeService.conn.Reducers.InventorySort(State.inventoryEntityId);

        [SapTarget]
        private void Transfer() => InventoryState.TransferAll(InventoryState.Get(State.inventoryEntityId), UIState.GetFocusedInventories().FirstOrDefault(x => x != State.inventoryEntityId));

        private void Setup(DeployableStateV2 deployable)
        {
            if (deployable == null) return;

            var ownerId = deployable.OwnerId;

            var playerState = PlayerState.Get(ownerId);
            var inventory = InventoryState.GetByOwner(deployable.EntityId, 0);

            SetDescriptionId(deployable.DeployableDescriptionId);
            SetUsername(playerState.CensoredUsername);
            SetupPockets(inventory);
        }

        private void SetupPockets(InventoryState inventory)
        {
            var inventoryPockets = inventory.Pockets;

            var isCargo = inventory.GetCargoPockets()?.Count > 0;

            SetInventoryEntityId(inventory.EntityId);
            SetModalSize(StorageUtils.GetModalSize(inventoryPockets.Count, isCargo));

            using (ManagedContext.New())
            {
                var pockets = new Children();
                for (int i = 0, n = inventoryPockets.Count; i < n; i++)
                {
                    pockets.Add(StoragePocket.Create(
                                    key: (ulong)i,
                                    disabled: State.disabled,
                                    inventoryEntityId: inventory.EntityId,
                                    ownerId: Props.entityId,
                                    index: i));
                }

                SetPockets(pockets);
            }
        }

        [SapTarget]
        private void ClearSplitPocket() => SetSplitPocket(null);

        private void SplitStackOption_OnAction(UIPocketKey pocketKey)
        {
            if (pocketKey.ownerId == Props.entityId)
            {
                SetSplitPocket(pocketKey);
            }
        }

        [SapTarget]
        private void OnPlayerProximityChanged(bool isPlayerWithinProximity)
        {
            SetDisabled(!isPlayerWithinProximity);
            SetupPockets(InventoryState.GetByOwner(Props.entityId));

            if (isPlayerWithinProximity)
            {
                UIState.FocusInventory(State.inventoryEntityId, true);
                return;
            }

            UIState.UnfocusInventory(State.inventoryEntityId);
        }

        [SapTarget]
        private void OnModalFocus() => UIState.FocusInventory(State.inventoryEntityId);

        [SapTarget]
        private void UIState_OnFocusedInventoriesChanged() => SetIsFocused(UIState.IsFocusedInventory(State.inventoryEntityId));
    }

    [RishValueType]
    public struct DeployableModalProps
    {
        public ulong entityId;
    }

    [RishValueType]
    public struct DeployableModalState
    {
        public bool disabled;
        public ulong inventoryEntityId;
        public int descriptionId;
        public RishString username;
        public Children pockets;
        public Modal.Size modalSize;
        public UIPocketKey? splitPocket;
        public bool isFocused;
    }
}