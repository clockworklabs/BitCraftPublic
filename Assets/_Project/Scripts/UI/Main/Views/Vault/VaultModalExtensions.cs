using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public static class VaultModalExtensions
    {
        public static string GetText(this CollectibleType type) => type switch
        {
            CollectibleType.BodyColor => "Body Color",
            CollectibleType.Mask => "Mask",
            CollectibleType.FaceAccessory => "Face Accessory",
            CollectibleType.FacialHair => "Facial Hair",
            CollectibleType.MaskPattern => "Mask Pattern",
            CollectibleType.Hair => "Hair Style",
            CollectibleType.HairColor => "Hair Color",
            CollectibleType.ClothesHead => "Head",
            CollectibleType.ClothesTorso => "Torso",
            CollectibleType.ClothesBelt => "Belt",
            CollectibleType.ClothesCape => "Cape",
            CollectibleType.Crown => "Crown",
            CollectibleType.ClothesLegs => "Legs",
            CollectibleType.ClothesArms => "Hands",
            CollectibleType.ClothesFeet => "Feet",
            CollectibleType.DeployableAppearanceOverride => "Deployable Appearance",
            CollectibleType.Title => "Title",
            CollectibleType.HousingFloor => "Floors",
            CollectibleType.HousingWalls => "Walls",

            _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
        };

        public static string GetIcon(this CollectibleType type) => type switch
        {
            CollectibleType.BodyColor => SimplifiedIcons.FaceColor,
            CollectibleType.Mask => SimplifiedIcons.Face,
            CollectibleType.FaceAccessory => SimplifiedIcons.FaceAccessory,
            CollectibleType.FacialHair => SimplifiedIcons.FacialHair,
            CollectibleType.MaskPattern => SimplifiedIcons.FacePattern,
            CollectibleType.Hair => SimplifiedIcons.Hair,
            CollectibleType.HairColor => SimplifiedIcons.HairColor,
            CollectibleType.ClothesHead => SimplifiedIcons.Head,
            CollectibleType.ClothesTorso => SimplifiedIcons.Shirt,
            CollectibleType.ClothesBelt => SimplifiedIcons.Belt,
            CollectibleType.ClothesCape => SimplifiedIcons.Cape,
            CollectibleType.ClothesLegs => SimplifiedIcons.Pants,
            CollectibleType.ClothesArms => SimplifiedIcons.Hands,
            CollectibleType.ClothesFeet => SimplifiedIcons.Shoes,
            CollectibleType.DeployableAppearanceOverride => SimplifiedIcons.Cart,
            CollectibleType.Title => BasicIcons.Accessory,
            CollectibleType.Crown => BasicIcons.Crown,
            CollectibleType.HousingFloor => BasicIcons.Hexagon,
            CollectibleType.HousingWalls => BasicIcons.House,

            _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
        };

        public static string GetText(this DeployableType type) => type switch
        {
            DeployableType.Boat => "Boat",
            DeployableType.Cache => "Cache",
            DeployableType.Cart => "Cart",
            DeployableType.Mount => "Mount",
            DeployableType.Stall => "Trader Stand",
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
        };

        public static string GetIcon(this DeployableType type) => type switch
        {
            DeployableType.Boat => BasicIcons.Ship,
            DeployableType.Cache => BasicIcons.Cache,
            DeployableType.Cart => BasicIcons.Wheel,
            DeployableType.Mount => BasicIcons.Mount,
            DeployableType.Stall => BasicIcons.Stall,
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
        };

        public static string GetIcon(this VaultModal.Tab tab) => tab switch
        {
            VaultModal.Tab.Closet => SimplifiedIcons.Shirt,
            VaultModal.Tab.Travel => SimplifiedIcons.Cart,
            VaultModal.Tab.Pets => SimplifiedIcons.Creatures,
            VaultModal.Tab.PremiumItems => SimplifiedIcons.PremiumItem,
            VaultModal.Tab.Emotes => SimplifiedIcons.Face,
            VaultModal.Tab.Shards => SimplifiedIcons.HexiteShardStore,
            VaultModal.Tab.Housing => SimplifiedIcons.Buildings,
            _ => throw new ArgumentOutOfRangeException(nameof(tab), tab, null)
        };

        public static string GetTitle(this VaultModal.Tab tab) => tab switch
        {
            VaultModal.Tab.Closet => "Closet",
            VaultModal.Tab.Travel => "Deployables",
            VaultModal.Tab.Pets => "Pets",
            VaultModal.Tab.PremiumItems => "Premium Items",
            VaultModal.Tab.Emotes => "Emotes",
            VaultModal.Tab.Shards => "Hexite Shards",
            VaultModal.Tab.Housing => "Housing",
            _ => throw new ArgumentOutOfRangeException(nameof(tab), tab, null)
        };

        public static string GetText(this VaultModal.SortType sortType) => sortType switch
        {
            VaultModal.SortType.Alphabetical => "A-Z",
            VaultModal.SortType.Rarity => "Rarity",
            _ => throw new ArgumentOutOfRangeException(nameof(sortType), sortType, null)
        };

        [RequiresManagedContext]
        public static void Sort(this RishList<VaultModal.CollectibleInfo> collectibles, VaultModal.SortType sortType)
        {
            switch (sortType)
            {
                case VaultModal.SortType.Alphabetical:
                    collectibles.Sort((left, right) => string.Compare(CollectibleDesc.Get(left.id).Name, CollectibleDesc.Get(right.id).Name, StringComparison.Ordinal));
                    break;
                case VaultModal.SortType.Rarity:
                    collectibles.Sort((left, right) => CollectibleDesc.Get(left.id).CollectibleRarity.CompareTo(CollectibleDesc.Get(right.id).CollectibleRarity));
                    break;
            }
        }
    }
}
