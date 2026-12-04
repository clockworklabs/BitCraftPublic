using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class ChestModal
    {
        public partial class ChestPocket : RishElement<ChestPocketProps>
        {
            protected override Element Render() => InventoryPocket.Create(pocketKey: Props.key);
        }

        [RishValueType]
        public struct ChestPocketProps
        {
            public ulong inventoryEntityId;
            public ulong ownerId;
            public int index;

            public UIPocketKey key => new()
            {
                inventoryEntityId = inventoryEntityId,
                ownerId = ownerId,
                itemId = InventoryState.Get(inventoryEntityId).Pockets[index]?.Contents.ItemId ?? 0,
                index = index,
                type = UIPocketKey.Type.LootChest
            };
        }
    }
}