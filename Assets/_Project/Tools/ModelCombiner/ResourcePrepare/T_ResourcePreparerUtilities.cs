using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace BitCraft
{
    public static class T_ResourcePreparerUtilities
    {
        public static bool CheckForNestedPrefabs(GameObject prefabInstanceRoot,
            out Dictionary<int, List<GameObject>> prefabsAll)
        {
            prefabsAll = new Dictionary<int, List<GameObject>>();

#if UNITY_EDITOR
            var prefabsProcessed = new HashSet<int>();
            foreach (var trans in prefabInstanceRoot.GetComponentsInChildren<Transform>())
            {
                if (trans.gameObject == prefabInstanceRoot) continue;
                
                var prefabReference = PrefabUtility.GetCorrespondingObjectFromSource(trans.gameObject);
                if (prefabReference != null)
                {
                    var rootPrefab = PrefabUtility.GetOutermostPrefabInstanceRoot(prefabReference);
                    if (rootPrefab != null &&
                        prefabsProcessed.Add(rootPrefab.GetInstanceID()) &&
                        CheckPrefabNesting(prefabInstanceRoot, trans.gameObject, out var otherPrefabs))
                    {
                        var transObjId = trans.gameObject.GetInstanceID();
                        if(!prefabsAll.TryGetValue(transObjId, out var prefabs))
                        {
                            prefabs = new List<GameObject>();
                            prefabsAll.Add(transObjId, prefabs);
                        }
                        prefabs.AddRange(otherPrefabs);
                    }
                }
            }
#endif

            return prefabsAll.Any();
        }

        public static bool CheckPrefabNesting(GameObject prefabRoot, GameObject prefab, out List<GameObject> otherPrefabs)
        {
            otherPrefabs = new List<GameObject>();

#if UNITY_EDITOR
            
            if (PrefabUtility.IsPartOfAnyPrefab(prefab))
            {
                var currentPrefab = prefab;

                while (PrefabUtility.IsPartOfAnyPrefab(currentPrefab))
                {
                    var parentPrefab = PrefabUtility.GetOutermostPrefabInstanceRoot(currentPrefab);

                    if (parentPrefab == null ||
                        // prefabRoot == parentPrefab ||
                        parentPrefab == currentPrefab)
                        break;

                    otherPrefabs.Add(parentPrefab);
                    currentPrefab = PrefabUtility.GetCorrespondingObjectFromSource(parentPrefab);
                }
            }

#endif

            return otherPrefabs.Any();
        }

        /// <summary>
        /// Sum vert count of all mesh filter mesh sub meshes.
        /// </summary>
        /// <param name="targetObj"></param>
        /// <param name="totalVertCount"></param>
        /// <param name="totalSubMeshCount"></param>
        /// <param name="materials"></param>
        public static void GetObjectModelStats(GameObject targetObj, out int totalVertCount, 
            out int totalSubMeshCount, out List<Material> materials)
        {
            var filters = targetObj.GetComponentsInChildren<MeshFilter>().Where(a => a.sharedMesh != null);

            totalSubMeshCount = 0;
            totalVertCount = 0;
            materials = new List<Material>();
            
            foreach (var filter in filters)
            {
                //ignore FadeDitherOpaque so that only the combined tree mesh is used
                if (filter.GetComponentInChildren<FadeDitherOpaque>() != null) continue;

                var mesh = filter.sharedMesh;
                
                totalSubMeshCount += mesh.subMeshCount;
                for (int i = 0; i < mesh.subMeshCount; i++)
                {
                    var subMesh = mesh.GetSubMesh(i);
                    totalVertCount += subMesh.vertexCount;
                }

                var rend = filter.GetComponent<Renderer>();
                if (rend == null) continue;

                foreach (var material in rend.sharedMaterials)
                {
                    if (materials.Contains(material)) continue;
                    materials.Add(material);
                }
            }
        }

        private static readonly Dictionary<byte, float> _frequencyScoreMap = new Dictionary<byte, float>()
        {
            {(byte)T_PrefabTypeCode.ColumnDecoration, 6},
            {(byte)T_PrefabTypeCode.Column, 1},
            {(byte)T_PrefabTypeCode.Resource, .5f},
            {(byte)T_PrefabTypeCode.Building, .1f},
            {(byte)T_PrefabTypeCode.Ruin, .025f},
            {(byte)T_PrefabTypeCode.Empire, .025f},
        };
        
        public static float GetFrequencyScoreForPrefabType(T_PrefabTypeCode prefabTypeCode)
        {
            return _frequencyScoreMap.GetValueOrDefault((byte)prefabTypeCode, 1f);
        }
    }
}