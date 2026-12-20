using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.NSlicing;
using Roots;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;
using Object = UnityEngine.Object;

namespace BitCraft.GameSystems.AssetManagement
{
    [ExecuteInEditMode]
    public static class AddressableAssetsManager
    {
        private static readonly Dictionary<string, Sprite> SpriteCache = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, NSliceSprite> NSliceSpriteCache = new Dictionary<string, NSliceSprite>();
        private static readonly Dictionary<string, Font> FontCache = new Dictionary<string, Font>();
        private static readonly Dictionary<string, GameObject> GameObjectCache = new Dictionary<string, GameObject>();

        private static void Load<T>(IResourceLocation location, Action<T> done) where T : class
        {
            Addressables.LoadAssetAsync<T>(location).Completed += handle =>
            {
                if (!handle.IsValid())
                {
                    done(null);
                    return;
                }
                switch (handle)
                {
                    case AsyncOperationHandle<Sprite> spriteHandle:
                        SpriteCache[location.PrimaryKey] = spriteHandle.Result;
                        break;
                    case AsyncOperationHandle<NSliceSprite> sliceSpriteHandle:
                        NSliceSpriteCache[location.PrimaryKey] = sliceSpriteHandle.Result;
                        break;
                    case AsyncOperationHandle<Font> fontHandle:
                        FontCache[location.PrimaryKey] = fontHandle.Result;
                        break;
                    case AsyncOperationHandle<GameObject> gameObjectHandle:
                        GameObjectCache[location.PrimaryKey] = gameObjectHandle.Result;
                        break;
                    default:
                        break;
                }
                done(handle.Result);
            };
        }

        private static void Load<T>(string address, Action<T> done) where T : class
        {
            switch (done)
            {
                case Action<Sprite> callback:
                    Sprite sprite;
                    if (SpriteCache.TryGetValue(address, out sprite))
                    {
                        callback(sprite);
                        return;
                    }
                    break;
                case Action<NSliceSprite> callback:
                    NSliceSprite nSliceSprite;
                    if (NSliceSpriteCache.TryGetValue(address, out nSliceSprite))
                    {
                        callback(nSliceSprite);
                        return;
                    }
                    break;
                case Action<Font> callback:
                    Font font;
                    if (FontCache.TryGetValue(address, out font))
                    {
                        callback(font);
                        return;
                    }
                    break;
                case Action<GameObject> callback:
                    GameObject gameObject;
                    if (GameObjectCache.TryGetValue(address, out gameObject))
                    {
                        callback(gameObject);
                        return;
                    }
                    break;
                default:
                    break;
            }

            Addressables.LoadResourceLocationsAsync(address, typeof(T)).Completed += location =>
            {
                if (!location.Result.Any())
                {
                    // No valid locations were found for this address and type
                    done(null);
                    return;
                }
                Load(location.Result.First(), done);
            };
        }

        private struct HandleWrapper<T> where T : Object
        {
            public string address;
            public string originalAddress;
            public AssetLoaded<T> callback;

            public void Load()
            {
                switch (callback)
                {
                    case AssetLoaded<Sprite> callback:
                        if (SpriteCache.TryGetValue(address, out var sprite))
                        {
                            callback(new Asset<Sprite>
                            {
                                address = originalAddress,
                                asset = sprite
                            });
                            return;
                        }
                        break;
                    case AssetLoaded<NSliceSprite> callback:
                        if (NSliceSpriteCache.TryGetValue(address, out var nSliceSprite))
                        {
                            callback(new Asset<NSliceSprite>
                            {
                                address = originalAddress,
                                asset = nSliceSprite
                            });
                            return;
                        }
                        break;
                    case AssetLoaded<Font> callback:
                        if (FontCache.TryGetValue(address, out var font))
                        {
                            callback(new Asset<Font>
                            {
                                address = originalAddress,
                                asset = font
                            });
                            return;
                        }
                        break;
                    case AssetLoaded<GameObject> callback:
                        if (GameObjectCache.TryGetValue(address, out var gameObject))
                        {
                            callback(new Asset<GameObject>
                            {
                                address = originalAddress,
                                asset = gameObject
                            });
                            return;
                        }
                        break;
                }

                Addressables.LoadResourceLocationsAsync(address, typeof(T)).Completed += OnLoad;
            }

            private void Load(IResourceLocation location)
            {
                Addressables.LoadAssetAsync<T>(location).Completed += OnLoad;
            }

            private void OnLoad(AsyncOperationHandle<IList<IResourceLocation>> handle)
            {
                if (!handle.IsValid())
                {
                    callback?.Invoke(new Asset<T>
                    {
                        address = originalAddress,
                        asset = null
                    });
                    return;
                }

                var result = handle.Result;
                if (!result.Any())
                {
                    callback?.Invoke(new Asset<T>
                    {
                        address = originalAddress,
                        asset = null
                    });
                    return;
                }

                Load(result.First());
            }

            private void OnLoad(AsyncOperationHandle<T> handle)
            {
                if (!handle.IsValid())
                {
                    callback?.Invoke(new Asset<T>
                    {
                        address = originalAddress,
                        asset = null
                    });
                    return;
                }

                switch (handle)
                {
                    case AsyncOperationHandle<Sprite> spriteHandle:
                        SpriteCache[address] = spriteHandle.Result;
                        break;
                    case AsyncOperationHandle<NSliceSprite> sliceSpriteHandle:
                        NSliceSpriteCache[address] = sliceSpriteHandle.Result;
                        break;
                    case AsyncOperationHandle<Font> fontHandle:
                        FontCache[address] = fontHandle.Result;
                        break;
                    case AsyncOperationHandle<GameObject> gameObjectHandle:
                        GameObjectCache[address] = gameObjectHandle.Result;
                        break;
                    default:
                        break;
                }

                callback?.Invoke(new Asset<T>
                {
                    address = originalAddress,
                    asset = handle.Result
                });
            }
        }

        // private static void Load<T>(string address, AddressablesLoadCallback<T> done) where T : class
        // {
        //     switch (done)
        //     {
        //         case AddressablesLoadCallback<Sprite> callback:
        //             if (SpriteCache.TryGetValue(address, out var sprite))
        //             {
        //                 callback(address, sprite);
        //                 return;
        //             }
        //             break;
        //         case AddressablesLoadCallback<NSliceSprite> callback:
        //             if (NSliceSpriteCache.TryGetValue(address, out var nSliceSprite))
        //             {
        //                 callback(address, nSliceSprite);
        //                 return;
        //             }
        //             break;
        //         case AddressablesLoadCallback<Font> callback:
        //             if (FontCache.TryGetValue(address, out var font))
        //             {
        //                 callback(address, font);
        //                 return;
        //             }
        //             break;
        //         case AddressablesLoadCallback<GameObject> callback:
        //             if (GameObjectCache.TryGetValue(address, out var gameObject))
        //             {
        //                 callback(address, gameObject);
        //                 return;
        //             }
        //             break;
        //         default:
        //             break;
        //     }
        //     
        //     Addressables.LoadResourceLocationsAsync(address, typeof(T)).Completed += handle =>
        //     {
        //         if (!handle.IsValid())
        //         {
        //             if (done != null)
        //             {
        //                 var handleAddress = GetAddress<IList<IResourceLocation>>(handle);
        //                 done(handleAddress, null);
        //             }
        //
        //             return;
        //         }
        //
        //         var result = handle.Result;
        //         if (!result.Any())
        //         {
        //             if (done != null)
        //             {
        //                 var handleAddress = GetAddress<IList<IResourceLocation>>(handle);
        //                 done(handleAddress, null);
        //             }
        //
        //             return;
        //         }
        //
        //         var address = result.First();
        //         Load(address, done);
        //     };
        // }

        private static void LoadAll<T>(object key, Action<IList<T>> done) where T : class
        {
            Addressables.LoadResourceLocationsAsync(key, typeof(T))
            .Completed += handle =>
            {
                if (!handle.Result.Any())
                {
                    done(null);
                    return;
                }
                var locations = handle.Result;
                var waitFor = locations.Count;
                var received = 0;
                var assets = new List<T>();
                for (var i = 0; i < locations.Count; i++)
                {
                    var location = locations[i];
                    Load(location, (T asset) =>
                    {
                        assets.Add(asset);
                        received += 1;
                        if (received == waitFor)
                        {
                            done(assets);
                        }
                    });
                }
            };
        }

        private static void LoadAll<T>(List<string> addresses, Action<IList<T>> done) where T : class
        {
            Addressables.LoadResourceLocationsAsync(addresses, Addressables.MergeMode.Union, typeof(T))
            .Completed += handle =>
            {
                if (!handle.Result.Any())
                {
                    done(null);
                    return;
                }
                var locations = handle.Result;
                var waitFor = locations.Count;
                var received = 0;
                var assets = new List<T>();
                for (var i = 0; i < locations.Count; i++)
                {
                    var location = locations[i];
                    Load(location, (T asset) =>
                    {
                        assets.Add(asset);
                        received += 1;
                        if (received == waitFor)
                        {
                            done(assets);
                        }
                    });
                }
            };
        }

        public static void PreLoadUISprites(Action done)
        {
            LoadAll<Sprite>("ui element", sprites => done());
        }

        public static void PreLoadUIFonts(Action done)
        {
            LoadAll<Font>("ui element", sprites => done());
        }

        // Premium item icons are 1024x1024 because the Hexite Exchange shows them large. Preloading all of
        // them kept several hundred MB of textures resident for the whole session, so they're left to load
        // when a view first shows them.
        private const string PremiumIconFolder = "PremiumIcons/";

        public static void PreLoadItemSprites(IList<ItemDesc> items, Action done)
        {
            var itemCount = 0;
            var total = items.Count;
            foreach (var item in items)
            {
                var pathsAndCounts = AssetPath.ParseAssetPath(item.IconAssetName);
                var paths = pathsAndCounts.Select(p => p.Item1).Where(p => !p.StartsWith(PremiumIconFolder)).ToList();
                if (paths.Count == 0)
                {
                    itemCount += 1;
                    if (itemCount == total)
                    {
                        done();
                    }
                    continue;
                }

                AddressableAssetsManager.LoadSprites(paths, sprites =>
                {
                    itemCount += 1;
                    if (itemCount == total)
                    {
                        done();
                    }
                });
            }
        }

        public static void PreLoadItemModels(IList<ItemDesc> items, Action done)
        {
            var itemCount = 0;
            var total = items.Count;
            foreach (var item in items)
            {
                AddressableAssetsManager.LoadPrefab(item.ModelAssetName, gameObjects =>
                {
                    itemCount += 1;
                    if (itemCount == total)
                    {
                        done();
                    }
                });
            }
        }

        public static void LoadFromGuid<T>(string guid, Action<T> done) where T : Object
        {
            Addressables.LoadAssetAsync<T>(guid).Completed +=
                handle =>
                {
                    if (!handle.IsValid() || handle.Status != AsyncOperationStatus.Succeeded)
                    {
                        done?.Invoke(null);
                        return;
                    }
                    done?.Invoke(handle.Result);
                };
        }

        public static void LoadScriptableObject<T>(string name, Action<T> done) where T : ScriptableObject
        {
            var address = $"ScriptableObjects/{name}";
            Load(address, done);
        }

        public static void LoadScriptableObjects<T>(List<string> names, Action<IList<T>> done) where T : ScriptableObject
        {
            var addresses = names.Select(name => $"ScriptableObjects/{name}").ToList();
            LoadAll(addresses, done);
        }

        public static void LoadPrefab(string name, Action<GameObject> done)
        {
            var address = $"Prefabs/{name}";
            Load(address, done);
        }

        public static void LoadInterior(string name, Action<GameObject> done)
        {
            var address = $"Interiors/{name}";
            Load(address, done);
        }

        public static void LoadPrefabs(List<string> names, Action<IList<GameObject>> done)
        {
            var addresses = names.Select(name => $"Prefabs/{name}").ToList();
            LoadAll(addresses, done);
        }

        public static GameObject LoadPrefabFromCacheSync(string name)
        {
            var address = $"Prefabs/{name}";
            GameObject gameObject;
            if (GameObjectCache.TryGetValue(address, out gameObject))
            {
                return gameObject;
            }
            return null;
        }

        public static void LoadPrefab<T>(string name, Action<T> done) where T : MonoBehaviour
        {
            var address = $"Prefabs/{name}";
            Load(address, done);
        }

        public static void LoadPrefabs<T>(List<string> names, Action<IList<T>> done) where T : MonoBehaviour
        {
            var addresses = names.Select(name => $"Prefabs/{name}").ToList();
            LoadAll(addresses, done);
        }

        public static void LoadMaterial(string name, Action<Material> done)
        {
            var address = $"Materials/{name}";
            Load(address, done);
        }

        public static void LoadParticleEffect(string name, Action<GameObject> done)
        {
            var address = $"ParticleEffects/{name}";
            Load(address, done);
        }

        public static void LoadSprite(string name, Action<Sprite> done)
        {
            var address = $"Sprites/{name}";
            Load(address, done);
        }

        public static void LoadSprite(string name, AssetLoaded<Sprite> done)
        {
            var address = $"Sprites/{name}";

            var wrapper = new HandleWrapper<Sprite>
            {
                address = address,
                originalAddress = name,
                callback = done
            };

            wrapper.Load();
        }

        public static Sprite LoadSpriteFromCacheSync(string name)
        {
            var address = $"Sprites/{name}";
            return SpriteCache.TryGetValue(address, out var sprite) ? sprite : null;
        }

        public static void LoadSprites(List<string> names, Action<IList<Sprite>> done)
        {
            var addresses = names.Select(name => $"Sprites/{name}").ToList();
            LoadAll<Sprite>(addresses, done);
        }

        public static void LoadFont(string name, Action<Font> done)
        {
            var address = $"Fonts/{name}";
            Load(address, done);
        }

        public static void LoadFonts(List<string> names, Action<IList<Font>> done)
        {
            var addresses = names.Select(name => $"Fonts/{name}").ToList();
            LoadAll(addresses, done);
        }

        public static void LoadJson(string name, Action<TextAsset> done)
        {
            var address = $"JsonConfig/{name}";
            Load(address, done);
        }

        public static void LoadNSlicedSprite(string name, Action<NSliceSprite> done)
        {
            var address = $"Sprites/{name}";
            Load(address, done);
        }

        public static void LoadNSlicedSprites(List<string> names, Action<IList<NSliceSprite>> done)
        {
            var addresses = names.Select(name => $"Sprites/{name}").ToList();
            LoadAll<NSliceSprite>(addresses, done);
        }

        public static void LoadI18NCsv(string name, Action<TextAsset> done)
        {
            var address = $"I18N/{name}";
            Load(address, done);
        }
    }

}