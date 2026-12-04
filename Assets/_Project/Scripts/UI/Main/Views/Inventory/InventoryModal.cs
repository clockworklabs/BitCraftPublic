using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class InventoryModal : RishElement<NoProps, InventoryModalState>, IMountingListener
    {
        void IMountingListener.ElementDidMount()
        {
            AbilityConvert.OnAction += ConvertOption_OnAction;
            AbilitySplitStack.OnAction += SplitStackOption_OnAction;
            AbilityWithdrawFromWallet.OnAction += AbilityWithdrawFromWallet_OnAction;
            UIState.OnFocusedInventoriesChanged += Sappy.UIState_OnFocusedInventoriesChanged;
        }

        void IMountingListener.ElementWillUnmount()
        {
            AbilityConvert.OnAction -= ConvertOption_OnAction;
            AbilitySplitStack.OnAction -= SplitStackOption_OnAction;
            AbilityWithdrawFromWallet.OnAction -= AbilityWithdrawFromWallet_OnAction;
            UIState.OnFocusedInventoriesChanged -= Sappy.UIState_OnFocusedInventoriesChanged;

            UIState.UnfocusInventory(State.entityId);
        }

        protected override Element Render() => UniqueModal.Create(
            type: ModalType.Inventory,
            size: Modal.Size.XS,
            isFocusedInventory: State.isFocused,
            onFocus: Sappy.OnModalFocus,
            content: Content.Create(
                inventoryEntityId: State.entityId,
                onClickWithdrawButton: OnClickWithdrawButton),
            overlay: State.conversionPocket.HasValue
                ? new ModalOverlay
                {
                    border = RTLDetails.Simple(),
                    content = InventoryConvertItemInsetOverlay.Create(
                        pocket: State.conversionPocket.Value,
                        closeAction: ClearConversionPocket)
                }
                : State.splitPocket.HasValue
                    ? new ModalOverlay
                    {
                        border = RTLDetails.Simple(),
                        content = InventorySplitStackInsetOverlay.Create(
                            pocket: State.splitPocket.Value,
                            closeAction: ClearSplitPocket)
                    }
                    : State.withdrawPocket.HasValue
                        ? new ModalOverlay
                        {
                            border = RTLDetails.Simple(),
                            content = WalletWithdrawInsetOverlay.Create(
                                pocket: State.withdrawPocket.Value,
                                closeAction: ClearWithdrawPocket)
                        }
                        : Element.Null);

        private void OnClickWithdrawButton(UIPocketKey obj)
        {
            SetWithdrawPocket(obj);
        }

        private void ClearConversionPocket() => SetConversionPocket(null);

        private void ClearSplitPocket() => SetSplitPocket(null);
        private void ClearWithdrawPocket() => SetWithdrawPocket(null);

        private void ConvertOption_OnAction(UIPocketKey pocketKey)
        {
            if (pocketKey.ownerId == Player.LocalEntityId)
            {
                SetConversionPocket(pocketKey);
            }
        }

        private void SplitStackOption_OnAction(UIPocketKey pocketKey)
        {
            if (pocketKey.ownerId == Player.LocalEntityId)
            {
                SetSplitPocket(pocketKey);
            }
        }

        private void AbilityWithdrawFromWallet_OnAction(UIPocketKey pocketKey)
        {
            if (pocketKey.ownerId == Player.LocalEntityId)
            {
                SetWithdrawPocket(pocketKey);
            }
        }

        [SapTarget]
        private void OnModalFocus() => UIState.FocusInventory(State.entityId);

        [SapTarget]
        private void UIState_OnFocusedInventoriesChanged() => SetIsFocused(UIState.IsFocusedInventory(State.entityId));
    }

    [RishValueType]
    public struct InventoryModalState
    {
        public ulong entityId;
        public UIPocketKey? conversionPocket;
        public UIPocketKey? splitPocket;
        public UIPocketKey? withdrawPocket;
        public bool isFocused;

        [Default]
        private static InventoryModalState Default => new() { entityId = Player.Local.Inventory.EntityId };
    }
}