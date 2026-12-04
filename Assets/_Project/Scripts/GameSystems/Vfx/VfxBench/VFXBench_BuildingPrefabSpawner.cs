using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BitCraft.StaticData;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.Serialization;

#if UNITY_EDITOR
using UnityEditor;
#endif
#if UNITY_EDITOR && ODIN_INSPECTOR
using Sirenix.Utilities.Editor;
#endif

namespace BitCraft.VFX
{
    public class VFXBench_BuildingPrefabSpawner : MonoBehaviour
    {
        [Serializable]
        public struct SpawnGroup
        {
            public static List<string> Types { get; private set; }

            public string groupName;

            [ValueDropdown("GetTypes", IsUniqueList = true, DrawDropdownForListElements = false,
                SortDropdownItems = true)]
            public List<string> buildingTypes;

            public float displaySize;

            public float displaySpacing;

            public static IEnumerable GetTypes()
            {
                if (Types != null)
                    return Types;

                StaticDataCache<Building>.Refresh();
                Types = StaticDataCache<Building>.Get()
                    .SelectMany(b => b.functions.Select(f => f.buildingType.DisplayName))
                    .Distinct()
                    .ToList();

                return Types;
            }
        }

        [ListDrawerSettings(ListElementLabelName = "groupName")]
        public List<SpawnGroup> groups;

        public GameObject displayGroupPrefab;

#if UNITY_EDITOR
        [Button]
        public void Spawn()
        {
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
            
            StaticDataCache<Building>.Refresh();
            var buildings = StaticDataCache<Building>.Get()
                .Where(b => group.buildingTypes.Any(t => b.functions.Any(f => f.buildingType.DisplayName == t)))
                .OrderBy(b => b.id);

            int index = 0;
            foreach (var b in buildings)
            {
                int slot = index; // Some weird quirk of C# - using index directly in the line below results in all AddDisplays pointing to the same slot.

                if (!string.IsNullOrEmpty(b.modelAssetName))
                {
                    Addressables.LoadAssetAsync<GameObject>($"Prefabs/{b.modelAssetName}").Completed +=
                        handle =>
                        {
                            if (handle.Result != null) 
                                groupComponent.AddDisplay(handle.Result, slot, b.name);
                        };
                }
                else
                {
                    groupComponent.AddDisplay(null, slot, b.name);
                }

                index++;
            }
        }

        [Button]
        private void WhatsMissing()
        {
            var selectedTypes = groups.SelectMany(g => g.buildingTypes).ToList();
            
            var overlaps = selectedTypes.GroupBy(type => type)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key);

            SpawnGroup.GetTypes();

            var missing = SpawnGroup.Types.Where(type => !selectedTypes.Contains(type));

            EditorUtility.DisplayDialog("Missing Util", 
                $"Overlaps: {string.Join(", ", overlaps)}\n\nMissing: {string.Join(", ", missing)}", 
                "OK");
        }
#endif
    }
}