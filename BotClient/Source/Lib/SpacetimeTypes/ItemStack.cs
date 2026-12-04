namespace BitCraft.Spacetime
{
    public partial class ItemStack
    {
        public ItemStack(ItemStack other) : this()
        {
            ItemId = other.ItemId;
            Quantity = other.Quantity;
            ItemType = other.ItemType;
        }

        public ItemStack Clone()
        {
            return new ItemStack(this);
        }
        
        public ItemDesc GetItem(DbConnection regionConnection) => regionConnection.Db.ItemDesc.Id.Find(ItemId);
        public CargoDesc GetCargo(DbConnection regionConnection) => regionConnection.Db.CargoDesc.Id.Find(ItemId);
        public string GetName(DbConnection regionConnection) => ItemType == ItemType.Item ? GetItem(regionConnection).Name : GetCargo(regionConnection).Name;
    }

    public partial class InputItemStack
    {
        public static implicit operator ItemStack(InputItemStack inputItemStack) => new ItemStack(inputItemStack.ItemId, inputItemStack.Quantity, inputItemStack.ItemType, null);
    }

}