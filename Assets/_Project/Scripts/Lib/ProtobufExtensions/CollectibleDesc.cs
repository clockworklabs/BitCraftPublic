using System;
using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class CollectibleDesc
    {
        private static Dictionary<int, int> ItemDeedToCollectibleId;
        public static bool Initialized { get; private set; }

        public static readonly Dictionary<CollectibleType, string> CategoryNames = new Dictionary<CollectibleType, string>
        {
            { CollectibleType.BodyColor, "Body Color" },
            { CollectibleType.Hair, "Hairstyle" },
            { CollectibleType.FacialHair, "Facial Hair" },
            { CollectibleType.HairColor, "HairColor" },
            { CollectibleType.Mask, "Mask" },
            { CollectibleType.FaceAccessory, "Face Accessory" },
            { CollectibleType.MaskPattern, "MaskPattern" },
            { CollectibleType.Nameplate, "Nameplate" },
            { CollectibleType.Emblem, "Emblem" },
            { CollectibleType.ClothesArms, "Arms" },
            { CollectibleType.ClothesFeet, "Feet" },
            { CollectibleType.ClothesHead, "Head" },
            { CollectibleType.ClothesLegs, "Legs" },
            { CollectibleType.ClothesBelt, "Belt" },
            { CollectibleType.ClothesCape, "Cape" },
            { CollectibleType.ClothesTorso, "Torso" },
            { CollectibleType.Deployable, "Deployable" },
            { CollectibleType.DeployableAppearanceOverride, "Deployable Appearance" },
            { CollectibleType.Title, "Title" },
            { CollectibleType.Crown, "Crown" },
        };
        public static readonly Dictionary<Rarity, string> RarityColors = new Dictionary<Rarity, string>
        {
            { Rarity.Default, "9d9d9d" },
            { Rarity.Common, "ffffff" },
            { Rarity.Uncommon, "1eff00" },
            { Rarity.Rare, "6099ff" },
            { Rarity.Epic, "a335ee" },
            { Rarity.Legendary, "ff8000" },
        };

        public static IEnumerable<CollectibleDesc> Enumerator => SpacetimeService.conn.Db.CollectibleDesc.Iter();

        public static void Init()
        {
            ItemDeedToCollectibleId = new Dictionary<int, int>();
            foreach (var collectible in Enumerator)
            {
                ItemDeedToCollectibleId.TryAdd(collectible.ItemDeedId, collectible.Id);
            }
            Initialized = true;
        }

        public static CollectibleDesc Get(int id) => SpacetimeService.conn.Db.CollectibleDesc.Id.Find(id);
        public static bool TryGet(int id, out CollectibleDesc result)
        {
            result = Get(id);
            return result != null;
        }
        public static CollectibleDesc GetByName(string name) => Enumerator.FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
        public static bool TryGetByName(string name, out CollectibleDesc result)
        {
            result = GetByName(name);
            return result != null;
        }

        public static string GetDetails(int id) => GetDetails(Get(id));
        public static string GetDetails(CollectibleDesc collectible)
        {
            if (collectible == null)
            {
                return null;
            }

            var type = collectible.CollectibleType;
            var rarity = collectible.CollectibleRarity;
            string str = $"<b>{{0}}</b>\n{{1}} - <#{{2}}>{{3}}</color>\n{{4}}|~{collectible.Name}|~{CategoryNames[type]}|~{RarityColors[rarity]}|~{rarity}|~{(collectible.Locked ? "Unwithdrawable" : "Withdrawable")}";
            if (!string.IsNullOrEmpty(collectible.Description))
            {
                str = $"{{0}}\n{{1}}\n|~{str}|~{collectible.Description}";
            }

            return str;
        }

        public static bool IsCollectibleLocked(int collectibleId)
        {
            return Get(collectibleId)?.Locked ?? false;
        }

        public static bool IsItemDeed(int itemId)
        {
            return ItemDeedToCollectibleId.ContainsKey(itemId);
        }

        public static bool TryGetCollectibleFromItemDeed(int itemId, out CollectibleDesc collectible)
        {
            ItemDeedToCollectibleId.TryGetValue(itemId, out var id);
            collectible = id == 0 ? null : Get(id);
            return id != 0;
        }

        public static CollectibleDesc GetCollectibleFromItemDeed(int itemId)
        {
            ItemDeedToCollectibleId.TryGetValue(itemId, out var id);
            return id == 0 ? null : Get(id);
        }
    }
}