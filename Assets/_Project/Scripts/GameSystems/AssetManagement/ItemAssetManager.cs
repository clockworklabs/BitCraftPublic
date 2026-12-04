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