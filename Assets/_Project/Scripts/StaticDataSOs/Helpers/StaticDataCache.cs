using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BitCraft.StaticData
{
    /// <summary>
    /// Lazy loads static data scriptable objects and stores them. Call Get() to get all static data scriptable objects
    /// of a given type in the project. Note that the cache of static data won't change until Refresh() is called, so
    /// it's highly recommended you do so if your code changes static data and then tries to access it again via Get().
    /// </summary>
    public static class StaticDataCache
    {
        private static Dictionary<Type, List<StaticDataScriptableObject>> _caches = new();
        public static IEnumerable<StaticDataScriptableObject> Get(Type t)
        {
            if (!_caches.TryGetValue(t, out var cache) || cache.Count == 0)
            {
                Generate(t);
                cache = _caches[t];
            }
            return cache;
        }

        public static void Refresh(Type t)
        {
            Generate(t);
        }

        public static void RefreshAll()
        {
            _caches = new();
        }

        private static void Generate(Type t)
        {
#if UNITY_EDITOR
            var cache = AssetDatabaseExtensions.DeepFindAllAssetsOfType(t, StaticDataHelper.StaticDataSOPath)?
                .Cast<StaticDataScriptableObject>().ToList() ?? new List<StaticDataScriptableObject>();
            _caches[t] = cache;
#else
            Debug.LogError("Cannot make a call to StaticDataCache in builds! StaticDataCache is intended for editor-time only. " +
                           "To access static data in-game, rather access the appropriate Desc table.");
#endif
        }
    }

    /// <summary>
    /// Lazy loads static data scriptable objects and stores them. Call Get() to get all static data scriptable objects
    /// of a given type in the project. Note that the cache of static data won't change until Refresh() is called, so
    /// it's highly recommended you do so if your code changes static data and then tries to access it again via Get().
    /// </summary>
    public static class StaticDataCache<T> where T : StaticDataScriptableObject
    {
        public static IEnumerable<T> Get()
        {
            return StaticDataCache.Get(typeof(T)).OfType<T>();
        }

        public static void Refresh()
        {
            StaticDataCache.Refresh(typeof(T));
        }
    }
}