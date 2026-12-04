namespace BitCraft.Spacetime
{
    public partial class ItemListPossibility
    {
        public bool Drops(int id, ItemType type)
        {
            foreach (var item in Items)
            {
                if ((item.ItemId == id && item.ItemType == type) || (ItemDesc.TryGet(item.ItemId, out var itemDesc) && ItemListDesc.TryGet(itemDesc.ItemListId, out var nestedItemListDesc) && nestedItemListDesc.IsAGuaranteedDrop(id, type)))
                {
                    return true;
                }
            }

            return false;
        }
    }
}