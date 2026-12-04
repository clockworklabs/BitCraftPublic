using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class LostItemsModal
    {
        public partial class LostItemPocket : RishElement<LostItemPocketProps>
        {
            protected override Element Render()
            {
                var frame = Props.isCargo ?
                    CargoInstance.Create(
                        id: Props.itemId,
                        quantity: Props.quantity,
                        selectable: true,
                        buttonType: ButtonType.PickupItemFromPile,
                        action: PickUp) :
                    ItemInstance.Create(
                        id: Props.itemId,
                        quantity: Props.quantity,
                        durability: Props.durability,
                        selectable: true,
                        buttonType: ButtonType.PickupItemFromPile,
                        action: PickUp);
                return Pocket.Create(
                    pocketKey: new UIPocketKey
                    {
                        inventoryEntityId = 0,
                        ownerId = Player.LocalEntityId,
                        itemId = Props.itemId,
                        index = Props.pocketIndex,
                        forceIsCargo = Props.isCargo,
                        type = UIPocketKey.Type.LostItem,
                    },
                    frame: frame,
                    disabledFrame: Props.isCargo ?
                    CargoInstance.Create(
                        id: Props.itemId,
                        quantity: Props.quantity,
                        disabled: true) :
                    ItemInstance.Create(
                        id: Props.itemId,
                        quantity: Props.quantity,
                        durability: Props.durability,
                        disabled: true));
            }

            private void PickUp() => LocalPlayerAction.RetrieveLostItem(Props.buildingEntityId, Props.itemId, Props.isCargo, Props.durability.HasValue ? Props.durability.Value : 0);
        }

        [RishValueType]
        public struct LostItemPocketProps
        {
            public ulong buildingEntityId;
            public int pocketIndex;
            public int itemId;
            public bool isCargo;
            public int quantity;
            public int? durability;
        }
    }
}