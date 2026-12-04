using System.Collections.Generic;
using System.Linq;
using System.Text;

#if UNITY_EDITOR
using UnityEditor;
#endif

using UnityEngine;

namespace BitCraft
{
    [ExecuteInEditMode]
    public class T_ResourcePreparer : MonoBehaviour
    {
        public List<MeshFilter> MeshFiltersToIgnoreInModelCombine;
        public string CombinedModelsFolderPath = "_Project/StaticAssets/CombinedModels/_Combined";

        public GameObject Container;
        private StringBuilder _statsStringBuilder = new();

        public bool ValidTargetCount => Container.transform.childCount == 1;

        public bool HasValidTarget => ValidTargetCount &&
                                      // !TargetHasMesh &&
                                      TargetIsPrefab;

        public bool TargetIsPrefab
        {
            get
            {
                #if UNITY_EDITOR
                return PrefabUtility.GetOutermostPrefabInstanceRoot(Child0) != null;
                #else
                return false;
                #endif
            }
        }

        public bool TargetHasMesh
        {
            get
            {
                var meshFilter = Child0.GetComponent<MeshFilter>();
                return meshFilter != null && meshFilter.sharedMesh != null;
            }
        } 
        
#if BITCRAFT_MESHCOMBINER
        private T_ModelCombiner _modelCombiner;
#endif

        public Transform Child0 => Container.transform.GetChild(0);

        private GameObject _lastPreparedInstance;
        public GameObject LastPreparedInstance => _lastPreparedInstance;
        
        private GameObject _lastPreparedPrefab;
        public GameObject LastPreparedPrefab => _lastPreparedPrefab;
        
        private GameObject _targetObj;
        public GameObject TargetObject => _targetObj;

        private Dictionary<int, string> _indexedChildren = new();
        public Dictionary<int, string> IndexedChildren => _indexedChildren;

        private Dictionary<int, List<GameObject>> _prefabGroups = new();
        public Dictionary<int, List<GameObject>> PrefabGroups => _prefabGroups;
        
        private bool _appliedChanges;
        public bool AppliedChanges => _appliedChanges;

        private List<Renderer> _billboardingRenderers = new();
        public List<Renderer> BillboardingRenderers => _billboardingRenderers;

         [Tooltip("Modifier to understand performance impact of total vert count in a scene.")]
        private float _frequencyScore = 1f;

        private T_PrefabTypeCode _selectedPrefabTypeCode;
        public T_PrefabTypeCode SelectedPrefabTypeCode
        {
            get => _selectedPrefabTypeCode;
            set => _selectedPrefabTypeCode = value;
        }
        
        public float FrequencyScore
        {
            get => _frequencyScore;
            set => _frequencyScore = value;
        }

        private int _totalVertCount;
        public int TotalVertCount => _totalVertCount;
        
        private int _totalSubMeshCount;
        public int TotalSubMeshCount => _totalSubMeshCount;

        private List<Material> _uniqueMaterials = new();
        public List<Material> UniqueMaterials => _uniqueMaterials;

        private bool _destroyObjects = true;
        public bool DestroyObjects
        {
            get => _destroyObjects;
            set => _destroyObjects = value;
        }

        public void PrepareGameResource()
        {
            #if UNITY_EDITOR
            if (!HasValidTarget)
            {
                return;
            }
            
            var prefabInstanceToCombineMeshes = Child0;

            _lastPreparedPrefab = PrefabUtility.GetCorrespondingObjectFromOriginalSource(prefabInstanceToCombineMeshes.gameObject);
            _lastPreparedInstance = prefabInstanceToCombineMeshes.gameObject;
            
            _statsStringBuilder.Clear();
            
            var createLODGroup = prefabInstanceToCombineMeshes.GetComponentInChildren<FadeDitherOpaque>() != null;
            var generateUVMap = false;
            var destroyCombinedChildren = true;
#if BITCRAFT_MESHCOMBINER
            _modelCombiner = new T_ModelCombiner(prefabInstanceToCombineMeshes.gameObject, CombinedModelsFolderPath,
                _statsStringBuilder, _destroyObjects, true, createLODGroup,
                generateUVMap, true, false);
            
            _modelCombiner.SetToIgnore(MeshFiltersToIgnoreInModelCombine);
            _modelCombiner.Combine();
#else
            Debug.LogWarning("Combining meshes requires the Mesh Combiner package (BITCRAFT_MESHCOMBINER).");
#endif
            #endif
        }

        public void DeleteCreatedFilesFolders()
        {
#if BITCRAFT_MESHCOMBINER
            if (_modelCombiner == null) return;
            
            #if UNITY_EDITOR

            foreach (var assetPath in _modelCombiner.AssetPaths)
            {
                AssetDatabase.DeleteAsset(assetPath);
            }
            
            foreach (var folderPath in _modelCombiner.FolderPaths)
            {
                Debug.Log($"deleting {folderPath}");
                AssetDatabase.DeleteAsset(folderPath);
            }
            
            #endif
#endif
        }

        public void Reset()
        {
            _lastPreparedInstance = null;
            _lastPreparedPrefab = null;
            _targetObj = null;
            _indexedChildren = new();
            _prefabGroups = new();
            _billboardingRenderers = new();
            _totalVertCount = _totalSubMeshCount = 0;
            _uniqueMaterials = new();
            
            MeshFiltersToIgnoreInModelCombine.Clear();
        }

        public void UpdateTargetObject(GameObject targetObj)
        {
            _targetObj = targetObj;
            _indexedChildren = _targetObj.GetComponentsInChildren<Transform>()
                                         .ToDictionary(a => a.gameObject.GetInstanceID(),
                                             b => b.gameObject.name);

            _billboardingRenderers = targetObj.GetComponentsInChildren<Renderer>().Where(a =>
                a.sharedMaterials.Any(b => b.HasProperty(T_ModelCombinerUtilities.BillboardProperty) &&
                                           b.GetInt(T_ModelCombinerUtilities.BillboardProperty) == 1)).ToList();

            RefreshModelStats();
            T_ResourcePreparerUtilities.CheckForNestedPrefabs(targetObj, out _prefabGroups);
        }

        public void RefreshModelStats()
        {
            T_ResourcePreparerUtilities.GetObjectModelStats(_targetObj, out _totalVertCount, out _totalSubMeshCount, out _uniqueMaterials);
        }


        public void ApplyChangesToPrefab()
        {
            #if UNITY_EDITOR
            _appliedChanges = true;
            PrefabUtility.ApplyPrefabInstance(_lastPreparedInstance, InteractionMode.AutomatedAction);
            Reset();
            #endif
        }

        public void RevertChangesToPrefab()
        {
            #if UNITY_EDITOR
            //delete files/folders created
            DeleteCreatedFilesFolders();
            PrefabUtility.RevertPrefabInstance(_targetObj, InteractionMode.AutomatedAction);
            Reset();
            #endif
        }
    }
}
