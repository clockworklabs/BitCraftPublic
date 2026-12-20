using UnityEngine;
using BitCraft.Spacetime;

namespace BitCraft.GameSystems.AssetManagement
{

    public class ItemAssetManager
    {
        public static Sprite DefaultSprite;
        public static GameObject DefaultModelPrefab;

        public static Sprite GetIcon(int id, int quantity = 0)
        {
            var address = AssetPath.AddressFromItemAndQuantity(ItemDesc.Get(id), quantity);
            var sprite = AddressableAssetsManager.LoadSpriteFromCacheSync(address);
            if (sprite != null)
            {
                return sprite;
            }
            return DefaultSprite;
        }

        /// <summary>
        /// Loads the icon if it isn't cached yet (premium icons aren't preloaded). Calls back immediately
        /// when cached, otherwise once loaded; falls back to <see cref="DefaultSprite"/>.
        /// </summary>
        public static void LoadIcon(int id, int quantity, System.Action<Sprite> done)
        {
            var address = AssetPath.AddressFromItemAndQuantity(ItemDesc.Get(id), quantity);
            AddressableAssetsManager.LoadSprite(address, sprite => done(sprite != null ? sprite : DefaultSprite));
        }

        public static GameObject GetModel(int id)
        {
            var address = ItemDesc.Get(id).ModelAssetName;
            var prefab = AddressableAssetsManager.LoadPrefabFromCacheSync(address);
            if (prefab != null)
            {
                return prefab;
            }
            return DefaultModelPrefab;
        }
    }

}