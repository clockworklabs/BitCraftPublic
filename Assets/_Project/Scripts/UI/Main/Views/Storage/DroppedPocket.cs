using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class DroppedInventoryModal
    {
        public partial class DroppedPocket : RishElement<DroppedPocketProps>
        {
            protected override Element Render()
            {
                var frame = Props.isCargo
                    ? CargoInstance.Create(
                        id: Props.itemId,
                        quantity: Props.quantity,
                        selectable: true,
                        buttonType: ButtonType.PickupItemFromPile,
                        action: PickUp)
                    : ItemInstance.Create(
                        id: Props.itemId,
                        quantity: Props.quantity,
                        durability: Props.durability,
                        selectable: true,
                        buttonType: ButtonType.PickupItemFromPile,
                        action: PickUp);

                var disabledFrame = Props.isCargo
                    ? CargoInstance.Create(
                        id: Props.itemId,
                        quantity: Props.quantity,
                        disabled: true)
                    : ItemInstance.Create(
                        id: Props.itemId,
                        quantity: Props.quantity,
                        durability: Props.durability,
                        disabled: true);

                return Pocket.Create(
                    pocketKey: new UIPocketKey
                    {
                        inventoryEntityId = Props.entityId,
                        ownerId = Props.entityId,
                        itemId = Props.itemId,
                        index = Props.pocketIndex,
                        type = UIPocketKey.Type.DroppedInventory,
                    },
                    frame: frame,
                    disabledFrame: disabledFrame);
            }

            private void PickUp() => LocalPlayerAction.PickUpItems(Props.pocketIndex, Props.itemId, Props.entityId, false);
        }

        [RishValueType]
        public struct DroppedPocketProps
        {
            public ulong entityId;
            public int pocketIndex;
            public int itemId;
            public bool isCargo;
            public int quantity;
            public int? durability;
        }
    }
}