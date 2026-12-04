using System.Collections.Generic;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class MarketplaceModal : RishElement<MarketplaceModalProps>
    {
        public enum Tabs { Buy, Sell, Orders, Count }

        public const int MaxSellOrderPrice = int.MaxValue - 1;

        public static bool CanCreateListing(ItemType itemType, int itemId) => itemType switch
        {
            ItemType.Item => ItemDesc.Get(itemId) is { CannotListOnMarketplace: false },
            ItemType.Cargo => CargoDesc.Get(itemId) is { CannotListOnMarketplace: false },
            _ => false
        };

        private static List<ItemDescription> _descriptions;
        public static List<ItemDescription> Descriptions
        {
            get
            {
                if (_descriptions == null)
                {
                    _descriptions = new List<ItemDescription>();
                    foreach (var item in ItemDesc.Enumerator)
                    {
                        if (!item.CompendiumEntry || item.ItemListId > 0 || item.Id == 1 /* hex coin */) continue;
                        _descriptions.Add(new ItemDescription
                        {
                            id = item.Id,
                            type = ItemType.Item,
                            name = item.Name.ToLowerInvariant(),
                            tier = item.Tier,
                            tag = item.Tag.ToLowerInvariant(),
                            rarity = item.Rarity,
                        });
                    }
                    foreach (var cargo in CargoDesc.Enumerator)
                    {
                        _descriptions.Add(new ItemDescription
                        {
                            id = cargo.Id,
                            type = ItemType.Cargo,
                            name = cargo.Name.ToLowerInvariant(),
                            tier = cargo.Tier,
                            tag = cargo.Tag.ToLowerInvariant(),
                            rarity = cargo.Rarity,
                        });
                    }

                    _descriptions.Sort((a, b) =>
                    {
                        var tierComparison = a.tier.CompareTo(b.tier);
                        if (tierComparison != 0) return tierComparison;

                        var typeComparison = a.type.CompareTo(b.type);
                        if (typeComparison != 0) return typeComparison;


                        var stringComparison = string.CompareOrdinal(a.name, b.name);
                        if (stringComparison != 0) return stringComparison;

                        return ((int)a.rarity).CompareTo((int)b.rarity);
                    });
                }

                return _descriptions;
            }
        }

        protected override Element Render() => InteriorModal.Create(
            entityId: Props.entityId,
            title: "Marketplace",
            size: Modal.Size.XXXL,
            positioningKey: "Marketplace",
            content: Content.Create(buildingEntityId: Props.entityId));

        public struct ItemDescription
        {
            public int id;
            public ItemType type;
            public Rarity rarity;
            public RishString name;
            public int tier;
            public RishString tag;
        }
    }

    [RishValueType]
    public struct MarketplaceModalProps
    {
        public ulong entityId;
    }
}
