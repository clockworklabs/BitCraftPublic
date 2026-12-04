using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BitCraft.StaticData;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Rendering;

namespace BitCraft
{
    [ExecuteInEditMode]
    public class T_GamePrefabStats : MonoBehaviour
    {


        private class T_PrefabInfo
        {
            public string Name;
            public List<MeshFilter> MeshFilters = new();
            public List<SkinnedMeshRenderer> SkinnedMeshRenderers;
            public Dictionary<string, int> Scripts = new();
            public string AddressablePath;
            public T_PrefabTypeCode PrefabType;

            public T_PrefabInfo(string name, T_PrefabTypeCode prefabType, string addressablePath)
            {
                Name = name;
                PrefabType = prefabType;
                AddressablePath = addressablePath;
            }


            public void LogScript(string name)
            {
                if (Scripts.TryGetValue(name, out var count))
                {
                    count++;
                    Scripts[name] = count;
                }
                else
                {
                    Scripts.Add(name, 1);
                }
            }
        }

        private List<T_PrefabInfo> _prefabInfos = new();

        public List<GameObject> ColumnPrefabs = new();
        public List<GameObject> DecorationPrefabs = new();
        public string OutputPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);

        public bool GatheringStats => Progress is < 1 and >= 0;

        private int _resourceCount;
        private int _buildingCount;
        private int _resourceCountMax;
        private int _buildingCountMax;

        public float Progress
        {
            get
            {
                var resourceProg = _resourceCountMax > 0 ? (float)_resourceCount / _resourceCountMax : -1;
                var buildingProg = _buildingCountMax > 0 ? (float)_buildingCount / _buildingCountMax : -1;

                return (resourceProg + buildingProg) / 2f;
            }
        }

        public void GatherAndPrintModelInformation()
        {
            _prefabInfos.Clear();
            _resourceCount = _buildingCount = 0;
            _resourceCountMax = _buildingCountMax = 0;

            //resources
            LoadResourcePrefabs();

            //buildings
            LoadBuildingPrefabs();

            //columns
            foreach (var columnPrefab in ColumnPrefabs)
            {
                CollectModelInfo(columnPrefab, T_PrefabTypeCode.Column, string.Empty);
            }

            //decorations
            foreach (var decorationPrefab in DecorationPrefabs)
            {
                CollectModelInfo(decorationPrefab, T_PrefabTypeCode.ColumnDecoration, string.Empty);
            }

            StartCoroutine(WaitForLoadFinished());
        }

        public IEnumerator WaitForLoadFinished()
        {
            yield return null;

            while (_resourceCount < _resourceCountMax ||
                   _buildingCount < _buildingCountMax)
            {
                // Debug.Log($"Progress {_resourceCount}/{_resourceCountMax} | {_buildingCount}/{_buildingCountMax}");
                yield return null;
            }

            PrintPrefabStats();
        }

        private void LoadResourcePrefabs()
        {
            StaticDataCache<Resource>.Refresh();
            var resources = StaticDataCache<Resource>.Get().OrderBy(r => r.resourceName).ToList();
            _resourceCountMax = resources.Count;
            foreach (var resource in resources)
            {
                if (string.IsNullOrWhiteSpace(resource.modelAssetName))
                {
                    Debug.LogError($"Resource '{resource.DisplayName}' ({resource.id}) has no model address.", resource);
                    _resourceCount++;
                    continue;
                }
                var path = $"ScriptableObjects/{resource.modelAssetName}";
                Addressables.LoadAssetAsync<ResourceModels>(path).Completed +=
                    handle =>
                    {
                        if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded &&
                            handle.Result != null && handle.Result.available != null)
                            CollectModelInfo(handle.Result.available, T_PrefabTypeCode.Resource, path);
                        else
                            Debug.LogError($"Resource '{resource.DisplayName}' ({resource.id}) model not found: {path}", resource);
                        _resourceCount++;
                    };
            }
        }

        private void LoadBuildingPrefabs()
        {
            StaticDataCache<Building>.Refresh();
            var buildings = StaticDataCache<Building>.Get().Distinct().ToList();
            _buildingCountMax = buildings.Count();

            foreach (var b in buildings)
            {
                if (!string.IsNullOrEmpty(b.modelAssetName))
                {
                    Addressables.LoadAssetAsync<GameObject>($"Prefabs/{b.modelAssetName}").Completed +=
                        handle =>
                        {
                            if (handle.Result != null) CollectModelInfo(handle.Result, T_PrefabTypeCode.Building, $"Prefabs/{b.modelAssetName}");
                            _buildingCount++;
                        };
                }
                else
                {
                    _buildingCount++;
                }
            }
        }

        private void CollectModelInfo(GameObject obj, T_PrefabTypeCode prefabType, string addressablePath)
        {
            var filters = obj.GetComponentsInChildren<MeshFilter>().ToList();
            var skinnedMeshRenderers = obj.GetComponentsInChildren<SkinnedMeshRenderer>().ToList();
            var scripts = new Dictionary<string, int>();
            var prefabInfo = new T_PrefabInfo(obj.name, prefabType, addressablePath)
            {
                MeshFilters = filters,
                Scripts = scripts,
                SkinnedMeshRenderers = skinnedMeshRenderers
            };

            //collect filters & scripts
            foreach (var comp in obj.GetComponentsInChildren<Component>())
            {
                //ignore comps
                if (comp is Transform) continue;
                prefabInfo.LogScript(comp.GetType().ToString());
            }

            _prefabInfos.Add(prefabInfo);
        }

        private void PrintPrefabStats()
        {
            var sb = new StringBuilder();

            //NAME, VERT COUNT, MESH COUNT SUM, SUBMESH (VERTS), SCRIPTS (COUNT), NESTED PREFABS, PREFAB NESTED (T/F), VFX WARNINGS
            foreach (var prefabInfo in _prefabInfos)
            {
                var vertCount = 0;
                var meshCount = 0;
                var meshNameVertCountString = string.Empty;
                var scriptString = string.Empty;

                var meshNameVertCountSB = new StringBuilder();
                if (prefabInfo.MeshFilters.Any() ||
                    prefabInfo.SkinnedMeshRenderers.Any())
                {
                    meshNameVertCountSB.Append("\"");
                }

                var meshes = new List<(SubMeshDescriptor, string)>();

                //collect mesh filters
                foreach (var filter in prefabInfo.MeshFilters)
                {
                    //ignore FadeDitherOpaque so that only the combined tree mesh is used
                    if (filter.GetComponentInChildren<FadeDitherOpaque>() != null) continue;

                    var mesh = filter.sharedMesh;
                    if (mesh == null) continue;
                    for (int i = 0; i < mesh.subMeshCount; i++)
                    {
                        var subMesh = mesh.GetSubMesh(i);
                        meshes.Add((subMesh, $"{mesh.name} Sub Mesh {i + 1}"));

                        var subMeshVertCount = subMesh.vertexCount;
                        vertCount += subMeshVertCount;
                    }

                    meshCount += mesh.subMeshCount;
                }

                //collect skinned mesh renderers
                foreach (var skinnedMeshRenderer in prefabInfo.SkinnedMeshRenderers)
                {
                    //ignore FadeDitherOpaque so that only the combined tree mesh is used
                    if (skinnedMeshRenderer.GetComponentInChildren<FadeDitherOpaque>() != null) continue;

                    var mesh = skinnedMeshRenderer.sharedMesh;
                    if (mesh == null) continue;
                    for (int i = 0; i < mesh.subMeshCount; i++)
                    {
                        var subMesh = mesh.GetSubMesh(i);
                        meshes.Add((subMesh, $"{mesh.name} Sub Mesh {i + 1}"));

                        var subMeshVertCount = subMesh.vertexCount;
                        vertCount += subMeshVertCount;
                    }

                    meshCount += mesh.subMeshCount;
                }

                //order by vert count
                foreach (var meshInfo in meshes.OrderByDescending(a => a.Item1.vertexCount))
                {
                    meshNameVertCountSB.Append($"{meshInfo.Item2} ({meshInfo.Item1.vertexCount})\n");
                }

                if (meshCount > 0)
                {
                    meshNameVertCountSB.Append("\"");
                }

                meshNameVertCountString = meshNameVertCountSB.ToString();

                var scriptSB = new StringBuilder();

                if (prefabInfo.Scripts.Any())
                {
                    scriptSB.Append("\"");
                }

                foreach (var script in prefabInfo.Scripts.OrderByDescending(a => a.Value))
                {
                    scriptSB.Append($"{script.Key} ({script.Value})\n");
                }

                if (prefabInfo.Scripts.Any())
                {
                    scriptSB.Append("\"");
                }

                scriptString = scriptSB.ToString();

                sb.AppendLine($"{prefabInfo.PrefabType.ToString()}, {prefabInfo.Name}, {vertCount}, {meshCount}, {meshNameVertCountString}, {scriptString}");
            }

            File.WriteAllText(Path.Combine(OutputPath, $"PrefabStats_{DateTime.Now:yy-MM-dd-mm-ss}.csv"), sb.ToString());
        }
    }
}