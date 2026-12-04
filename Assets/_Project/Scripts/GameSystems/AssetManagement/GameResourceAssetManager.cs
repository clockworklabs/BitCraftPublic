using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using BitCraft.Spacetime;

namespace BitCraft.GameSystems.AssetManagement
{
    public class GameResourceAssetManager
    {
        public static Dictionary<int, ResourceModels> ModelIndex = new Dictionary<int, ResourceModels>();

        public static ResourceModels DefaultModels = ScriptableObject.CreateInstance<ResourceModels>();

        public static void LoadAssets(Action done)
        {
            var totalCount = SpacetimeService.conn.Db.ResourceDesc.Iter().Count();
            var currentCount = 0;

            foreach (var resource in ResourceDesc.Enumerator)
            {
                var modelName = resource.ModelAssetName;
                AddressableAssetsManager.LoadScriptableObject<ResourceModels>(modelName, model =>
                {
                    ++currentCount;
                    if (model != null)
                    {
                        ModelIndex[resource.Id] = model;
                    }
                    if (currentCount == totalCount)
                    {
                        done();
                    }
                });
            }
        }

        public static ResourceModels GetModels(int id)
        {
            ResourceModels modelPrefab;
            ModelIndex.TryGetValue(id, out modelPrefab);
            if (modelPrefab != null)
            {
                return modelPrefab;
            }

            return DefaultModels;
        }

        public static bool IsDefaultModel(int id)
        {
            return !ModelIndex.ContainsKey(id);
        }

        public static int GetModelId(int id, float health, Biome biome)
        {
            // 1 encodes for resource
            if (ModelIndex.ContainsKey(id))
            {
                return (1 << 28) | ((int)biome << 24) | (id << 1) | (health > 0 ? 1 : 0);
            }

            return 1 << 28;
        }
    }
}