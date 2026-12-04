using Newtonsoft.Json;
using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class ItemStack
    {
        public const int HEX_COIN_ID = 1;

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

        public ItemStack(ItemDesc item, int quantity, ItemType itemType)
        {
            ItemId = item.Id;
            Quantity = quantity;
            ItemType = itemType;
        }

        public ItemStack(int itemId, int quantity, ItemType itemType)
        {
            ItemId = itemId;
            Quantity = quantity;
            ItemType = itemType;
        }

        public ItemStack(InputItemStack stack)
        {
            ItemId = stack.ItemId;
            Quantity = stack.Quantity;
            ItemType = ItemType.Item;
        }

        public static bool IsAutoCollect(int itemId)
        {
            if (CollectibleDesc.TryGetCollectibleFromItemDeed(itemId, out var collectibleDesc))
            {
                return collectibleDesc.AutoCollect;
            }
            if (KnowledgeScrollDesc.TryGet(itemId, out var knowledgeScrollDesc))
            {
                return knowledgeScrollDesc.AutoCollect;
            }

            return false;
        }

        public static bool IsAlreadyAutoCollected(int itemId)
        {
            if (CollectibleDesc.TryGetCollectibleFromItemDeed(itemId, out var collectibleDesc))
            {
                if (!collectibleDesc.AutoCollect)
                {
                    return false;
                }
                if (VaultState.TryGet(Player.LocalEntityId, out var vault))
                {
                    return vault.Collectibles.FirstOrDefault(c => c.Id == collectibleDesc.Id) != null;
                }
            }
            var knowledgeScroll = SpacetimeService.conn.Db.KnowledgeScrollDesc.ItemId.Find(itemId);
            if (knowledgeScroll != null)
            {
                if (!knowledgeScroll.AutoCollect)
                {
                    return false;
                }
                if (knowledgeScroll.SecondaryKnowledgeId != 0)
                {
                    return Discovery.AcquiredSecondaryKnowledge(knowledgeScroll.SecondaryKnowledgeId);
                }
                return Discovery.AcquiredSecondaryKnowledge(knowledgeScroll.ItemId);

            }
            return false;
        }


        [JsonIgnore]
        public ItemDesc Item => ItemDesc.Get(ItemId);
        [JsonIgnore]
        public CargoDesc Cargo => CargoDesc.Get(ItemId);
        [JsonIgnore]
        public int Volume => (ItemType == ItemType.Item ? Item.Volume : Cargo.Volume) * Quantity;
        [JsonIgnore]
        public string Name => ItemType == ItemType.Item ? Item.Name : Cargo.Name;

        [JsonIgnore] public bool IsHexCoin => ItemType == ItemType.Item && ItemId == HEX_COIN_ID;
    }

    public partial class InputItemStack
    {
        public InputItemStack(InputItemStack other) : this()
        {
            ItemId = other.ItemId;
            Quantity = other.Quantity;
            DiscoveryScore = other.DiscoveryScore;
        }

        public InputItemStack Clone()
        {
            return new InputItemStack(this);
        }

        public InputItemStack(ItemDesc item, int quantity)
        {
            ItemId = item.Id;
            Quantity = quantity;
        }

        public InputItemStack(ItemStack stack)
        {
            ItemId = stack.ItemId;
            Quantity = stack.Quantity;
        }

        [JsonIgnore]
        public ItemDesc Item => ItemDesc.Get(ItemId);
        [JsonIgnore]
        public CargoDesc Cargo => CargoDesc.Get(ItemId);
        [JsonIgnore]
        public int Volume => Item.Volume * Quantity;
        [JsonIgnore]
        public string Name => ItemType == ItemType.Item ? Item.Name : Cargo.Name;
    }

}