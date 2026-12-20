using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class QueuedNotifications
    {
        public partial class BuyOrderUpdate : RishElement<BuyOrderUpdateProps>
        {
            protected override Element Render() => OrderUpdate.Create(
                tagIcon: BasicIcons.ArrowDown,
                tagTitle: "Buy Order Completed",
                index: Props.index,
                total: Props.total,
                itemId: Props.itemId,
                itemType: Props.itemType,
                quantity: Props.quantity,
                description: $"{{0}} / {{1}} bought|~{Props.quantity}|~{Props.quantity + Props.remaining}",
                buildingName: "Collect at marketplace",
                claimEntityId: Props.claimEntityId);
        }

        [RishValueType]
        public struct BuyOrderUpdateProps
        {
            public int index;
            public int total;

            public int itemId;
            public ItemType itemType;
            public int quantity;
            public int remaining;
            public ulong claimEntityId;
        }
    }
}