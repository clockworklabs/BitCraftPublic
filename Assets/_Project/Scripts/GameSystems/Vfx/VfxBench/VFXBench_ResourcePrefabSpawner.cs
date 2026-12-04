using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BitCraft.StaticData;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

#if UNITY_EDITOR
using UnityEditor;
#endif
#if UNITY_EDITOR && ODIN_INSPECTOR
using Sirenix.Utilities.Editor;
#endif

namespace BitCraft.VFX
{
    public class VFXBench_ResourcePrefabSpawner : MonoBehaviour
    {
        [Serializable]
        public struct SpawnGroup
        {
            private static List<string> _tagList;

            public string groupName;

            [ValueDropdown("GetTags", IsUniqueList = true, DrawDropdownForListElements = false,
                SortDropdownItems = true)]
            public List<string> staticDataTags;

            public float displaySize;

            public float displaySpacing;

            public static void RefreshTags() => _tagList = null;

            public static IEnumerable<string> GetTags()
            {
                if (_tagList != null)
                    return _tagList;

                _tagList = StaticDataCache<Resource>.Get().Select(r => r.tag)
                    .Distinct()
                    .OrderBy(t => t)
                    .ToList();

                return _tagList;
            }
        }

        [ListDrawerSettings(ListElementLabelName = "groupName")]
        public List<SpawnGroup> groups;

        public GameObject displayGroupPrefab;

#if UNITY_EDITOR
        [Button]
        public void Spawn()
        {
            StaticDataCache<Resource>.Refresh();
            SpawnGroup.RefreshTags();
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                DestroyImmediate(transform.GetChild(i).gameObject);
            }

            float z = 0;
            foreach (var group in groups)
            {
                z += (group.displaySize + group.displaySpacing) / 2.0f;

                Spawn(group, z);

                z += (group.displaySize + group.displaySpacing) / 2.0f;
            }
        }

        private void Spawn(SpawnGroup group, float z)
        {
            var groupObj = (GameObject)PrefabUtility.InstantiatePrefab(displayGroupPrefab, transform);
            var groupComponent = groupObj.GetComponent<VFXBench_DisplayGroup>();
            groupObj.transform.position = new Vector3(0, 0, z);
            
            groupComponent.Setup(group.displaySize, group.displaySpacing, group.groupName);
            groupObj.name = group.groupName;

            var resources = StaticDataCache<Resource>.Get()
                .Where(r => group.staticDataTags.Contains(r.tag)).OrderBy(r => r.resourceName);

            int index = 0;
            foreach (var resource in resources)
            {
                if (string.IsNullOrWhiteSpace(resource.modelAssetName))
                {
                    Debug.LogError($"Resource '{resource.DisplayName}' ({resource.id}) has no model address.", resource);
                    continue;
                }
                var path = $"ScriptableObjects/{resource.modelAssetName}";
                int slot = index;
                Addressables.LoadAssetAsync<ResourceModels>(path).Completed +=
                    handle =>
                    {
                        if (handle.Status == AsyncOperationStatus.Succeeded && handle.Result != null && handle.Result.available != null)
                        {
                            if (groupComponent != null)
                                groupComponent.AddDisplay(handle.Result.available, slot);
                        }
                        else
                            Debug.LogError($"Resource '{resource.DisplayName}' ({resource.id}) model not found: {path}", resource);
                    };
                index++;
            }

        }
        
        [Button]
        private void WhatsMissing()
        {
            StaticDataCache<Resource>.Refresh();
            SpawnGroup.RefreshTags();
            var selectedTypes = groups.SelectMany(g => g.staticDataTags).ToList();
            
            var overlaps = selectedTypes.GroupBy(type => type)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key);

            var missing = SpawnGroup.GetTags().Where(tag => !selectedTypes.Contains(tag));

            EditorUtility.DisplayDialog("Missing Util", 
                $"Overlaps: {string.Join(", ", overlaps)}\n\nMissing: {string.Join(", ", missing)}", 
                "OK");
        }
#endif
    }
}