using System.Collections.Generic;
using System.IO;
using System.Linq;
using BitCraft.StaticData;
using BitCraft.WorldGeneration_4_0.Biomes;
using BitCraft.WorldGeneration_4_0.Resources;
using TMPro.EditorUtilities;
using UnityEditor;
using UnityEditor.AddressableAssets.Build.Layout;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace BitCraft
{
    public class BiomePrefabSpawner : EditorWindow
    {
        private class BiomeInfo
        {
            public Vector3 TopLeft;
            public Vector3 LabelScale;
            public string Name;
            public BiomeDefinition Biome;
            public List<ResourceTypeInfo> ResourceTypes;
        }

        public class ResourceTypeInfo
        {
            public Vector3 TopLeft;
            public Vector3 LabelScale;
            public string Name;
            public List<string> Tags;
            public ResourceTierInfo[] ResourceTiers;
            public float DisplaySize;
            public float DisplaySpacing;
        }

        public class ResourceTierInfo
        {
            public List<ResourceInfo> Resources;
        }

        public class ResourceInfo
        {
            public GameObject Prefab;
            public Vector3 TopLeft;
            public string IntendedName;
            public string ClumpName;
        }

        [MenuItem("BitCraft/Biome Prefab Spawner...")]
        private static void ShowWindow()
        {
            var window = GetWindow<BiomePrefabSpawner>();
            window.titleContent = new GUIContent("Biome Prefab Spawner");
            window.Show();
        }

        private List<BiomeInfo> _info;
        private BiomePrefabSpawnerProfile _profile;
        private List<ResourceDefinition> _allDefinitions;
        private int _numPrefabsLoaded = 0;
        private int _targetPrefabsToLoad = 0;

        private const float BiomeLabelWidth = 40;
        private const float ResTypeLabelWidth = 40;
        private const float LabelSpacing = 10;

        private void OnGUI()
        {
            _profile =
                EditorGUILayout.ObjectField("Profile", _profile, typeof(BiomePrefabSpawnerProfile), false) as
                    BiomePrefabSpawnerProfile;

            if (GUILayout.Button("Spawn"))
                Spawn();

            if (GUILayout.Button("Cancel"))
                Close();
        }

        private void Spawn()
        {
            if (_profile == null)
                return;

            _numPrefabsLoaded = 0;
            _targetPrefabsToLoad = 0;
            _allDefinitions =
                AssetDatabaseExtensions.DeepFindAllAssetsOfType<ResourceDefinition>(
                    "Assets/_Project/Tools/WorldGeneration4.0/Definitions/Resources").ToList();
            
            CalculateInfo();
        }

        private void CalculateInfo()
        {
            DataPass();
        }

        private void DataPass()
        {
            _info = new();

            foreach (var biome in _profile.biomes)
            {
                var biomeInfo = new BiomeInfo() { Name = biome.name, Biome = biome.biomeDefinition};

                var typeInfos = new List<ResourceTypeInfo>();
                foreach (var resourceType in _profile.resourceTypes)
                {
                    var typeInfo = new ResourceTypeInfo() { 
                        Name = resourceType.name, 
                        ResourceTiers = new ResourceTierInfo[10], 
                        Tags = resourceType.tagNames,
                        DisplaySize = resourceType.displaySize,
                        DisplaySpacing = resourceType.displaySpacing
                    };
                    for (int i = 0; i < typeInfo.ResourceTiers.Length; i++)
                    {
                        typeInfo.ResourceTiers[i] = new();
                        var tierInfo = typeInfo.ResourceTiers[i];
                        tierInfo.Resources = new();
                    }
                    typeInfos.Add(typeInfo);
                }

                biomeInfo.ResourceTypes = typeInfos;
                
                _info.Add(biomeInfo);
            }

            foreach (var clump in _allDefinitions)
            {
                foreach (var biome in clump.Biomes)
                {
                    var biomeInfos = _info.Where(b => b.Biome == biome.Biome);
                    foreach (var info in biomeInfos)
                    {
                        AddClumpToBiomeInfo(info, clump);
                    }
                }
            }
        }

        private void AddClumpToBiomeInfo(BiomeInfo biomeInfo, ResourceDefinition clump)
        {
            int clumpId = clump.ResourceDetails.ClumpId;
            var resources = StaticDataCache<ResourceClump>.Get().Where(entry => entry.id == clumpId)
                .SelectMany(entry => entry.placements.Select(p => p.resource))
                .Distinct();

            foreach (var r in resources)
            {
                var buckets = biomeInfo.ResourceTypes.Where(resType => resType.Tags.Contains(r.tag));
                foreach (var bucket in buckets)
                {
                    _targetPrefabsToLoad++;
                    Addressables.LoadAssetAsync<ResourceModels>($"ScriptableObjects/{r.modelAssetName}").Completed +=
                        handle =>
                        {
                            var resourceInfo = new ResourceInfo() { Prefab = handle.Result.available, IntendedName = r.DisplayName, ClumpName = clump.name};
                            bucket.ResourceTiers[r.tier - 1].Resources.Add(resourceInfo);
                            NotifyPrefabLoaded();
                        };
                }
            }
        }

        private void NotifyPrefabLoaded()
        {
            _numPrefabsLoaded++;
            if (_numPrefabsLoaded >= _targetPrefabsToLoad)
                SpawnPass();
        }

        private void SpawnPass()
        {
            Vector3 origin = Vector3.zero;

            GameObject root = new GameObject("Prefabs");

            foreach (var biome in _info)
            {
                biome.TopLeft = origin;
                
                GameObject biomeLabelObj = (GameObject)PrefabUtility.InstantiatePrefab(_profile.displayLabelPrefab, root.transform);
                var biomeLabel = biomeLabelObj.GetComponent<PrefabGroupDisplay>();
                
                origin.x += BiomeLabelWidth + LabelSpacing;
                
                foreach (var resourceType in biome.ResourceTypes)
                {
                    float resTypeBottom = origin.z - 20.0f;
                    
                    resourceType.TopLeft = origin;

                    GameObject resTypeLabelObj = (GameObject)PrefabUtility.InstantiatePrefab(_profile.displayLabelPrefab, root.transform);
                    var resTypeLabel = resTypeLabelObj.GetComponent<PrefabGroupDisplay>();
                    
                    origin.x += ResTypeLabelWidth + LabelSpacing;

                    foreach (var tier in resourceType.ResourceTiers)
                    {
                        foreach (var res in tier.Resources)
                        {
                            float halfSize = resourceType.DisplaySize / 2.0f;
                            var center = new Vector3(origin.x + _profile.tierColumnWidth / 2.0f, 0, origin.z - halfSize);
                            GameObject displayObj = (GameObject)PrefabUtility.InstantiatePrefab(_profile.displayPrefab, root.transform);
                            displayObj.transform.position = center;
                            var display = displayObj.GetComponent<PrefabDisplay>();
                            display.Setup(res.Prefab, resourceType.DisplaySize, res.IntendedName, res.ClumpName);

                            origin.z = origin.z - resourceType.DisplaySize - resourceType.DisplaySpacing;

                            if (origin.z < resTypeBottom)
                                resTypeBottom = origin.z;
                        }

                        origin.z = resourceType.TopLeft.z;
                        origin.x += _profile.tierColumnWidth;
                    }

                    var size = new Vector3(ResTypeLabelWidth, 1, origin.z - resTypeBottom);
                    resourceType.LabelScale = size;

                    resTypeLabelObj.transform.position =
                        resourceType.TopLeft + new Vector3(size.x / 2.0f, 0, -size.z / 2.0f);
                    resTypeLabel.Setup(resourceType.Name, resourceType.LabelScale);
                    
                    origin.z = resTypeBottom - 5.0f;
                    origin.x = resourceType.TopLeft.x;
                }
                
                biome.LabelScale = new Vector3(BiomeLabelWidth, 1, biome.TopLeft.z - origin.z);
                biomeLabel.transform.position =
                    biome.TopLeft + new Vector3(biome.LabelScale.x / 2.0f, 0, -biome.LabelScale.z / 2.0f);
                biomeLabel.Setup(biome.Name, biome.LabelScale);

                origin.z -= 20.0f;
                origin.x = biome.TopLeft.x;
            }

            SpawnColumnDividers(root.transform);
            SpawnRowBackgrounds(root.transform);
        }

        private void SpawnColumnDividers(Transform root)
        {
            int dividers = _info[0].ResourceTypes[0].ResourceTiers.Length + 1;
            Vector3 origin = Vector3.right * (ResTypeLabelWidth * 2 + LabelSpacing * 1.5f);
            origin.y = 0.15f;

            var lastBiome = _info[_info.Count - 1];
            float length =  lastBiome.LabelScale.z - lastBiome.TopLeft.z;

            for (int i = 0; i < dividers; i++)
            {
                var line = (GameObject)PrefabUtility.InstantiatePrefab(_profile.tierColumnPrefab, root);
                line.transform.position = origin + i * _profile.tierColumnWidth * Vector3.right;
                line.transform.localScale = new Vector3(1, 1, length);
            }
        }

        private void SpawnRowBackgrounds(Transform root)
        {
            int columns = _info[0].ResourceTypes[0].ResourceTiers.Length;
            float width = (ResTypeLabelWidth + LabelSpacing) * 2 + columns * _profile.tierColumnWidth;
            int i = 0;
            
            foreach (var biome in _info)
            {
                foreach (var resourceType in biome.ResourceTypes)
                {
                    var z = resourceType.TopLeft.z - resourceType.LabelScale.z / 2.0f;
                    var prefab = i % 2 == 0 ? _profile.rowEvenPrefab : _profile.rowOddPrefab;
                    var bg = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
                    bg.transform.position = new Vector3(0, 0, z);
                    bg.transform.localScale = new Vector3(width, 1, resourceType.LabelScale.z);
                    
                    i++;
                }
            }
        }
    }
}