using System;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;

namespace BitCraft.StaticData
{
    [Serializable]
    public struct Stack
    {
        [HorizontalGroup(width: 50), HideLabel]
        public int quantity;

        [HorizontalGroup(width: 90), HideLabel]
        public ItemType type;

        [HorizontalGroup, HideLabel, ShowIf(nameof(type), ItemType.Item)]
        public Item item;

        [HorizontalGroup, HideLabel, ShowIf(nameof(type), ItemType.Cargo)]
        public Cargo cargo;

        public Stack(Item item, int quantity)
        {
            this.item = item;
            this.quantity = quantity;
            type = ItemType.Item;
            cargo = null;
        }

        public Stack(Cargo cargo, int quantity)
        {
            this.cargo = cargo;
            this.quantity = quantity;
            type = ItemType.Cargo;
            item = null;
        }

        public override string ToString()
        {
            if (type == ItemType.Item)
            {
                return item != null ? $"{quantity}x {item.DisplayName}" : "Null Item";
            }

            return cargo != null ? $"{quantity}x {cargo.DisplayName}" : "Null Cargo";
        }

        public string NameNoQuantity()
        {
            if (type == ItemType.Item)
            {
                return item != null ? item.DisplayName : "Null Item";
            }

            return cargo != null ? cargo.DisplayName : "Null Cargo";
        }

        public ItemStack ToSats()
        {
            return new ItemStack()
            {
                ItemType = type,
                Quantity = quantity,
                ItemId = type == ItemType.Item ? item.id : cargo.id,
                Durability = type == ItemType.Item ? 0 : null
            };
        }

        public string GetHyperlink()
        {
            if (type == ItemType.Item)
            {
                return $"(item={(item != null ? item.id : 0)})";
            }
            return $"(cargo={(cargo != null ? cargo.id : 0)})";
        }
    }
}