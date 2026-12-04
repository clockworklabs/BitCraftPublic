using BitCraft.GameSystems.AssetManagement;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public class AddressablesLoader : AssetsLoader
    {
        protected override bool LoadAsset<T>(string address, AssetLoaded<T> callback)
        {
            if (callback == null || string.IsNullOrWhiteSpace(address))
            {
                return false;
            }

            if (callback is not AssetLoaded<UnityEngine.Sprite> spriteCallback)
            {
                Debug.LogError($"There are no loaders for type {typeof(T)}");
                return false;
            }

            AddressableAssetsManager.LoadSprite(address, spriteCallback);

            return true;
        }
    }
}