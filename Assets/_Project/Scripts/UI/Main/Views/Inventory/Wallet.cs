using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class InventoryModal
    {
        private partial class Wallet : RishElement<WalletProps, WalletState>, IMountingListener, IPropsListener
        {
            private static UIPocketKey PocketKey(int itemId, int index) => new()
            {
                inventoryEntityId = InventoryState.GetByOwner(Player.LocalEntityId, Player.WalletInventoryIndex).EntityId,
                ownerId = Player.LocalEntityId,
                itemId = itemId,
                index = index,
                type = UIPocketKey.Type.PlayerInventory
            };

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdated;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdated;
            }

            public void PropsDidChange()
            {
                SetupInventoryHasSpace(InventoryState.GetByOwner(Player.LocalEntityId));
                SetupQuantity(InventoryState.GetByOwner(Player.LocalEntityId, Player.WalletInventoryIndex));
            }

            public void PropsWillChange()
            {
            }

            protected override Element Render() => Div.Create(
                className: new ClassName
                {
                    "inventory-wallet",
                    "mx-auto",
                    "p-3"
                },
                children: new Children
                {
                    RTLSquare.Create(
                        className: new ClassName
                        {
                            "absolute-fill",
                            "themed",
                            "tint-wine--2"
                        },
                        details: RTLDetails.Simple()),
                    WalletItemPocket.Create(itemId: Props.itemId, index: Props.index),
                    SmallButton.Create(
                        className: "align-self-end",
                        icon: BasicIcons.Withdraw,
                        disabled: !State.inventoryHasSpace || State.quantity <= 0,
                        action: Withdraw)
                });

            private void Withdraw() => Props.onClickWithdrawButton?.Invoke(PocketKey(Props.itemId, Props.index));

            private void OnInventoryUpdated(EventContext ctx, InventoryState oldValue, InventoryState newValue)
            {
                if (newValue.OwnerEntityId != Player.LocalEntityId) return;

                switch (newValue.InventoryIndex)
                {
                    case Player.MainInventoryIndex:
                        SetupInventoryHasSpace(newValue);
                        break;
                    case Player.WalletInventoryIndex:
                        SetupQuantity(newValue);
                        break;
                }
            }

            private void SetupInventoryHasSpace(InventoryState state) => SetInventoryHasSpace(state != null && state.Pockets.Any(a => a.Contents == null || a.Contents.ItemId == Props.itemId));
            private void SetupQuantity(InventoryState state) => SetQuantity(state?.Pockets[Props.index].Contents?.Quantity ?? 0);

        }

        [RishValueType]
        public struct WalletProps
        {
            [IgnoreComparison]
            public Action<UIPocketKey> onClickWithdrawButton;
            public int itemId;
            public int index;
        }

        [RishValueType]
        public struct WalletState
        {
            public int quantity;
            public bool inventoryHasSpace;
        }
    }
}