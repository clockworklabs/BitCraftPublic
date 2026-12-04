using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using HexGridUtil;
using UnityEngine.AddressableAssets;

namespace BitCraft.WorldGeneration_4_0
{
    public static class WorldGenStaticDataCache
    {
        public static Dictionary<int, HexCoordinates[]> ResourceFootprints = new Dictionary<int, HexCoordinates[]>();
        public static Dictionary<int, HexCoordinates[]> ResourceClumpFootprints = new Dictionary<int, HexCoordinates[]>();
        public static Dictionary<int, GameObject> ResourcePrefabs = new Dictionary<int, GameObject>();

        private static void GenerateResourceCache()
        {
            ResourceFootprints.Clear();

            // Extract resource footprint data
            StaticDataCache<Resource>.Refresh();
            var rows = StaticDataCache<Resource>.Get();
            foreach (var row in rows)
            {
                var id = row.id;
                ResourceFootprints[id] = row.footprint.tiles
                    .Select(t => new HexCoordinates(t.x, t.z, Dimensions.OVERWORLD)).ToArray();
            }
        }

        private static void GenerateResourceClumpFootprints()
        {
            StaticDataCache<ResourceClump>.Refresh();
            ResourceClumpFootprints.Clear();

            foreach (var clump in StaticDataCache<ResourceClump>.Get())
            {
                List<HexCoordinates> cumulatedFootprints = new List<HexCoordinates>();
                for (int i = 0; i < clump.placements.Count; i++)
                {
                    var p = clump.placements[i];
                    var resourceId = p.resource.id;
                    var spawnOffset = new HexCoordinates(p.xz.x, p.xz.z, Dimensions.OVERWORLD);
                    var resourceFootprints = ResourceFootprints[resourceId];

                    if (resourceFootprints.Length == 0)
                    {
                        // Default (0,0) footprint
                        cumulatedFootprints.Add(spawnOffset);
                    }
                    else
                    {
                        foreach (var resourceFootprint in resourceFootprints)
                        {
                            var result = resourceFootprint + spawnOffset;
                            cumulatedFootprints.Add(result);
                        }
                    }
                }
                ResourceClumpFootprints[clump.id] = cumulatedFootprints.ToArray();
            }
        }

        public static void GenerateCache()
        {
            StaticDataCache<ResourceClump>.Refresh();
            GenerateResourceCache();
            GenerateResourceClumpFootprints();
        }

        public static void GeneratePrefabCache()
        {
#if UNITY_EDITOR
            // will that do a memory leak?
            ResourcePrefabs.Clear();

            // Extract resource footprint data
            var rows = StaticDataCache<Resource>.Get();
            foreach (var row in rows)
            {
                var id = row.id;
                var modelName = row.modelAssetName;

                var address = $"ScriptableObjects/{modelName}";
                var resourceModels = Addressables.LoadAssetAsync<ResourceModels>(address).WaitForCompletion();
                
                ResourcePrefabs[id] = resourceModels != null ? resourceModels.available : null;
            }
#endif
        }
    }
}