using System;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class InventoryModal
    {
        public partial class WalletWithdrawInsetOverlay : RishElement<WalletWithdrawInsetOverlayProps, WalletWithdrawInsetOverlayState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdated;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdated;

                Close();
            }

            void IPropsListener.PropsDidChange()
            {
                var inventory = InventoryState.Get(Props.pocket.inventoryEntityId);

                SetupPocket(inventory.Pockets[Props.pocket.index]);

                SetCount(State.pocketQuantity / 2);
            }

            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                var range = new Vector2Int(1, State.pocketQuantity);

                return VStack.Create(
                    gap: 3,
                    children: new Children
                    {
                        // Header Title
                        H4.Create(className: new ClassName { "themed", "text-azure", "align-self-center" },
                            text: "Withdraw"),

                        // Divider
                        RTL.Create(size: RTL.Size.S400, details: 4),
                        Div.Create(
                            className: "align-items-center",
                            children: ItemInstance.Create(
                                id: State.pocketItemId,
                                quantity: State.pocketQuantity)),
                        NumericInput.Create(
                            context: UIContext.Modal,
                            value: State.count,
                            range: range,
                            step: 1,
                            showSlider: true,
                            showMax: true,
                            onChange: SappyState.SetCount),

                        // Buttons
                        VStack.Create(
                            gap: 2,
                            children: new Children
                            {
                                SmallButton.Create(label: "Withdraw", action: ConfirmWithdraw,
                                    disabled: State.count < range.x || State.count > range.y),
                                SmallButton.Create(type: SmallButton.Type.Secondary, label: "Cancel",
                                    action: Close),
                            })
                    });
            }

            private void ConfirmWithdraw()
            {
                var walletPocket = Props.pocket;
                var wallet = InventoryState.Get(walletPocket.inventoryEntityId);
                var walletPocketContent = wallet.GetPocketContents(walletPocket.index);

                var inventoryPocketIndex = Player.Local.Inventory.Pockets.FindIndex(a =>
                    a.Contents?.ItemId == walletPocketContent.ItemId ||
                    a.Contents == null);

                if (inventoryPocketIndex >= 0)
                {
                    var otherPocketKey = new UIPocketKey
                    {
                        inventoryEntityId = Player.Local.Inventory.EntityId,
                        index = inventoryPocketIndex,
                        itemId = Player.Local.Inventory.Pockets[inventoryPocketIndex]?.Contents?.ItemId ?? 0,
                        type = UIPocketKey.Type.PlayerInventory,
                        ownerId = Player.LocalEntityId,
                    };
                    RequestManager.Shared.ItemStackMove(Props.pocket, otherPocketKey, State.count);
                }

                Close();
            }

            private void OnInventoryUpdated(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
            {
                if (newValue.EntityId == Props.pocket.inventoryEntityId)
                {
                    SetupPocket(newValue.Pockets[Props.pocket.index]);
                }
            }

            private void SetupPocket(BitCraft.Spacetime.Pocket pocket)
            {
                if (pocket == null)
                {
                    Close();
                    return;
                }

                if (pocket.Locked)
                {
                    Close();
                    return;
                }

                var contents = pocket.Contents;
                if (contents == null ||
                    contents.ItemId <= 0 ||
                    contents.Quantity <= 0)
                {
                    Close();
                    return;
                }

                SetPocketItemId(contents.ItemId);
                SetPocketQuantity(contents.Quantity);
            }

            private void SetCount(float v) => SetCount(Mathf.RoundToInt(v));

            private void Close() => Props.closeAction?.Invoke();
        }

        [RishValueType]
        public struct WalletWithdrawInsetOverlayProps
        {
            public UIPocketKey pocket;

            [IgnoreComparison] public Action closeAction;
        }

        [RishValueType]
        public struct WalletWithdrawInsetOverlayState
        {
            public int pocketItemId;
            public int pocketQuantity;

            public int count;
        }
    }
}