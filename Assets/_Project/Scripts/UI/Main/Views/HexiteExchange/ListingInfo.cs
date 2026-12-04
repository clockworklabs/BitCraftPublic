using BitCraft.Spacetime;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class HexiteExchange
    {
        public enum ListingType
        {
            PremiumItem,
            PremiumService,
            HexiteShards
        }

        [RishValueType]
        public struct ListingInfo
        {
            public int id;
            public RishString name;
            public RishString description;
            public RishString spriteAddress;
            public uint quantity;
            public uint baseQuantity;
            public float price;
            public float basePrice;
            public ListingType type;

            public uint BonusQuantity => quantity - baseQuantity;
            public uint BonusPercentage => (uint)Mathf.Round((float)BonusQuantity / baseQuantity * 100);

            public static implicit operator ListingInfo(PremiumItemDesc entry) => new()
            {
                id = entry.Id,
                name = entry.Name,
                description = entry.Description,
                spriteAddress = entry.ImageAddress,
                quantity = entry.Quantity,
                baseQuantity = entry.Quantity,
                price = entry.Price,
                basePrice = entry.BasePrice,
                type = ListingType.PremiumItem
            };

            public static implicit operator ListingInfo(PremiumServiceDesc entry) => new()
            {
                id = entry.Id,
                name = entry.Name,
                description = entry.Description,
                spriteAddress = entry.ImageAddress,
                quantity = 1,
                baseQuantity = 1,
                price = entry.ServiceType == PremiumServiceType.CharacterRename && PlayerUsernameState.Get(Player.LocalEntityId).Username == $"player{Player.LocalEntityId}" ? 0 : entry.Price,
                basePrice = entry.BasePrice,
                type = ListingType.PremiumService
            };

            public static implicit operator ListingInfo(HexiteExchangeEntryDesc entry) => new()
            {
                id = entry.Id,
                // name = $"{entry.ShardAmount} {entry.Name}",
                name = entry.Name,
                description = string.Empty,
                spriteAddress = entry.ImageAddress,
                quantity = entry.ShardAmount,
                baseQuantity = entry.BaseShardAmount,
                price = entry.Price,
                basePrice = entry.Price,
                type = ListingType.HexiteShards
            };
        }
    }
}