namespace BitCraft.Spacetime;

public partial class Pocket
{
    public Pocket(Pocket other) : this()
    {
        Volume = other.Volume;
        Contents = other.Contents?.Clone();
    }

    public Pocket Clone()
    {
        return new Pocket(this);
    }
}

public partial class InventoryState
{
    public InventoryState(InventoryState other) : this()
    {
        EntityId = other.EntityId;
        Pockets = other.Pockets.Select(item => item?.Clone()).ToList();
        InventoryIndex = other.InventoryIndex;
        CargoIndex = other.CargoIndex;
        OwnerEntityId = other.OwnerEntityId;
    }

    public InventoryState Clone()
    {
        return new InventoryState(this);
    }
    
    public List<PocketKey> ExtractPockets(IEnumerable<ItemStack> itemStacks, ulong entityId)
    {
        var extractedPockets = new List<PocketKey>();
        var tempInventory = Clone();

        foreach (var stack in itemStacks)
        {
            if (stack == null)
            {
                continue;
            }

            var quantity = stack.Quantity;
            for (var i = tempInventory.Pockets.Count - 1; i >= 0; --i)
            {
                var pocket = tempInventory.Pockets[i];
                if (pocket.Contents == null || pocket.Contents.Quantity == 0)
                {
                    continue;
                }

                var contents = pocket.Contents;
                if (contents.ItemId == stack.ItemId)
                {
                    extractedPockets.Add(new PocketKey
                    {
                        InventoryEntityId = EntityId,
                        PocketIndex = i,
                    });

                    if (quantity < contents.Quantity)
                    {
                        contents.Quantity = contents.Quantity - quantity;
                        pocket.Contents = contents;
                        quantity = 0;
                    }
                    else
                    {
                        pocket.Contents = null;
                        quantity = quantity - contents.Quantity;
                    }

                    tempInventory.Pockets[i] = pocket;
                    if (quantity == 0)
                    {
                        break;
                    }
                }
            }
        }

        return extractedPockets;
    }
}