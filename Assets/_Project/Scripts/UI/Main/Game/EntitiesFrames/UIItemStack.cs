using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public struct UIItemStack
    {
        public int id;
        public int quantity;
        public bool isCargo;
        public int? durability;

        public ItemType type => isCargo ? ItemType.Cargo : ItemType.Item;

        public static implicit operator ItemStack(UIItemStack pocket) => new()
        {
            ItemId = pocket.id,
            Quantity = pocket.quantity,
            ItemType = pocket.isCargo ? ItemType.Cargo : ItemType.Item,
            Durability = pocket.durability
        };
        public static implicit operator UIItemStack(ItemStack pocket) => new()
        {
            id = pocket.ItemId,
            quantity = pocket.Quantity,
            isCargo = pocket.ItemType == ItemType.Cargo,
            durability = pocket.Durability
        };

        public string GetName() => isCargo ? CargoDesc.Get(id)?.Name : ItemDesc.Get(id)?.Name;
    }
}