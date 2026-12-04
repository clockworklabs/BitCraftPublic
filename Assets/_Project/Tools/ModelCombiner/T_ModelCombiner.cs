// Mesh Combiner (Asset Store) is not redistributable; this internal art-pipeline tool needs it (BITCRAFT_MESHCOMBINER).
#if BITCRAFT_MESHCOMBINER
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using BitCraft._Project.StaticAssets.InProgress.Tree_package;
using BitCraft.VFX;
using BitCraft.VFX.Emitters;
#if GPU_INSTANCER
using GPUInstancer;
#endif
using UnityEngine;
using UnityEngine.VFX;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace BitCraft
{
    public class T_ModelCombiner
    {
        private GameObject _prefabInstance;

        private HashSet<MeshFilter> _toIgnore = new();

        private string _folderPath;
        private bool _destroyCombinedChildren;
        private bool _createLODGroup;
        private bool _generateUVMap;
        private bool _combineLODGroupsForNestedPrefabs;
        private bool _combineLODMeshesWithinEachNonPrefabLODGroup;
        private bool _overwriteExistingFiles;

        private StringBuilder _statsStringBuilder;

        private List<MeshFilter> _filters = new();
        private List<string> _cachedMeshPaths = new();
        private bool _didCombineLODs;
        private MeshCombiner _meshCombiner;
        private GameObject _meshCombinerObject;
        private List<Renderer> _renderers = new();
        private bool _savePrefab;

        private HashSet<string> _assetPaths = new();
        public HashSet<string> AssetPaths => _assetPaths;

        private HashSet<string> _folderPaths = new();
        public HashSet<string> FolderPaths => _folderPaths;

        public T_ModelCombiner(GameObject prefabInstance, string folderPath, StringBuilder statsStringBuilder,
            bool destroyCombinedChildren = true, bool combineLODGroupsForNestedPrefabs = true,
            bool createLODGroup = false, bool generateUVMap = false, bool overwriteExistingFiles = true,
            bool savePrefab = true)
        {
            _prefabInstance = prefabInstance;
            _folderPath = folderPath;
            _statsStringBuilder = statsStringBuilder;

            _destroyCombinedChildren = destroyCombinedChildren;
            _combineLODGroupsForNestedPrefabs = combineLODGroupsForNestedPrefabs;
            _createLODGroup = createLODGroup;
            _generateUVMap = generateUVMap;
            _overwriteExistingFiles = overwriteExistingFiles;
            _savePrefab = savePrefab;
        }

        public void SetToIgnore(List<MeshFilter> toIgnore)
        {
            _toIgnore.Clear();
            foreach (var toIgnoreMeshFilter in toIgnore)
            {
                _toIgnore.Add(toIgnoreMeshFilter);
            }
        }

        public void Combine()
        {
            if (_prefabInstance == null)
            {
                return;
            }

            //zero position so that created game objects are not offset
            _prefabInstance.transform.position = Vector3.zero;

            //get all filters
            _filters = _prefabInstance.GetComponentsInChildren<MeshFilter>()
                                        .Where(a => a.sharedMesh != null).ToList();

            //unnecessary to combine; skip
            if (_filters.Count() <= 1)
            {
                Debug.Log(
                    $"Prefab {_prefabInstance.gameObject.name} has {_filters.Count()} mesh(es) and does not need to me combined.");
                return;
            }

            //cache mesh count and renderers for logging
            var meshCount = _filters.Sum(a => 1 + a.sharedMesh.subMeshCount);

            _cachedMeshPaths = new List<string>();
            T_ModelCombinerUtilities.CleanUpLODGroups(_prefabInstance.gameObject);

            _didCombineLODs = false;

            //combine filters in each LOD in each LOD group
            if (_combineLODMeshesWithinEachNonPrefabLODGroup)
            {
                CombineLODMeshesWithinEachNonPrefabLODGroup();
            }

            if (_combineLODGroupsForNestedPrefabs)
            {
                CombineLODGroupsForNestedPrefabs();
            }

            CollectObjectsToIgnore();

            //unnecessary to combine; skip
            if (!_didCombineLODs &&
                _filters.Count() <= 1)
            {
                Debug.Log(
                    $"Prefab {_prefabInstance.gameObject.name} has {_filters.Count()} valid mesh(es) and does not need to me combined.");
                return;
            }

            _renderers = _prefabInstance.GetComponentsInChildren<Renderer>()
                                          .Where(a => !T_ModelCombinerUtilities.IgnoreCombineMesh(a, false))
                                          .ToList();

            //when creating an LOD group, create a child to be LOD 1
            _meshCombinerObject = _createLODGroup
                ? new GameObject($"{_prefabInstance.name} LOD 1")
                : _prefabInstance.gameObject;

            //create, initialize, and attach mesh combiner to prefab instance
            _meshCombiner =
                T_ModelCombinerUtilities.CreateAndInitializeMeshCombiner(_meshCombinerObject, _toIgnore.ToList(), _destroyCombinedChildren,
                    _createLODGroup, _folderPath, _generateUVMap);

            if (_createLODGroup)
            {
                _meshCombinerObject.transform.SetParent(_prefabInstance.transform);
            }

            //insert mesh filter because combiner expects GetComponentsInChildren, which includes combiner
            _filters.Insert(0, _meshCombinerObject.GetComponent<MeshFilter>());

            _meshCombiner.CombineMeshes(true, _filters.ToArray());

            DestroyUnnecessaryObjectsAndScripts();

            var meshCombinerSharedMesh =
                _meshCombiner.GetComponent<MeshFilter>().sharedMesh;

            if (meshCombinerSharedMesh != null &&
                meshCombinerSharedMesh.vertexCount > 0)
            {
                //save combined mesh
                MeshCombinerUtilities.SaveCombinedMesh(_meshCombiner.GetComponent<MeshFilter>().sharedMesh,
                    _folderPath, out var meshPath, out var createdFolderPath, _overwriteExistingFiles);
                AddAssetPath(meshPath, createdFolderPath);
            }
            else
            {
                Object.DestroyImmediate(_meshCombiner.GetComponent<Renderer>());
                Object.DestroyImmediate(_meshCombiner.GetComponent<MeshFilter>());
            }

            DeleteCachedMeshes();

            var resultMeshCount = _meshCombinerObject.GetComponentsInChildren<MeshFilter>()
                                                    .Where(a => a.sharedMesh != null).Sum(a =>
                                                        a.sharedMesh.subMeshCount + 1);
            _statsStringBuilder.Append(
                $"{_prefabInstance.name}: {meshCount} => " +
                $"{resultMeshCount}\n");

            //remove mesh combiner 
            Object.DestroyImmediate(_meshCombiner);

            //create LOD from previous meshes and new combined mesh.
            if (_createLODGroup)
            {
                CreateLODGroup();
            }

#if UNITY_EDITOR

            if (_savePrefab)
            {
                //apply prefab changes
                PrefabUtility.ApplyPrefabInstance(_prefabInstance.gameObject,
                    InteractionMode.AutomatedAction);
            }

#endif
        }

        private void CollectObjectsToIgnore()
        {
            var prefabChildren = _prefabInstance.GetComponentsInChildren<Transform>(true);

            //ignore VFX that enable and disable objects
            var vfxSources = _prefabInstance.GetComponentsInChildren<VFXSource>(true);
            foreach (var vfxSource in vfxSources)
            {
                if (vfxSource.behaviour is not OnPassiveCraft passiveCraft ||
                    passiveCraft.VisualRules == null) continue;

                foreach (var passiveCraftVisualRule in passiveCraft.VisualRules.rules)
                {
                    foreach (var objName in passiveCraftVisualRule.gameObjectNames)
                    {
                        var prefabChild = prefabChildren.FirstOrDefault(a => a.name.Equals(objName));
                        if (prefabChild == null)
                        {
                            Debug.LogWarning(
                                $"{objName} is referenced by {passiveCraftVisualRule.RuleName} but is not found in the hierarchy!");
                            continue;
                        }

                        if (!prefabChild.gameObject.activeInHierarchy) continue;

                        foreach (var filter in prefabChild.GetComponentsInChildren<MeshFilter>())
                        {
                            _filters.Remove(filter);
                        }
                    }
                }
            }

            //skip rotator refs
            var rotators = _prefabInstance.GetComponentsInChildren<RotatorVfx>();
            foreach (var rotatorVfx in rotators)
            {
                if (rotatorVfx.Rotators == null) continue;
                foreach (var entry in rotatorVfx.Rotators)
                {
                    foreach (var filter in entry.transformToRotate.GetComponentsInChildren<MeshFilter>())
                    {
                        _filters.Remove(filter);
                    }
                }
            }

            //collect filters to ignore
            foreach (var filter in _filters.ToList())
            {
                var parent = filter.transform.parent;

                if (_toIgnore.Contains(filter))
                {
                    _filters.Remove(filter);
                    continue;
                }

                if (T_ModelCombinerUtilities.IgnoreCombineMesh(filter.GetComponent<Renderer>(), true))
                {
                    _filters.Remove(filter);
                    continue;
                }

                if (parent.GetComponent<VisualEffect>() != null ||
                    parent.GetComponent<ParticleSystem>() != null)
                {
                    _filters.Remove(filter);
                    continue;
                }

                var ignored = false;
                for (var j = 0; j < parent.childCount; j++)
                {
                    var child = parent.GetChild(j);

                    if (child.GetComponent<VisualEffect>() != null ||
                        child.GetComponent<ParticleSystem>() != null)
                    {
                        _filters.Remove(filter);
                        ignored = true;
                        break;
                    }
                }

                if (ignored) continue;

                //parent has LOD group, likely children are LOD's. Don't want to combine LOD's
                var parentLODGroup = filter.GetComponentInParent<LODGroup>();
                if (parentLODGroup != null)
                {
                    //if create LOD, get all 0 LODs
                    if (!_createLODGroup ||

                        //in LOD but not 0
                        parentLODGroup.GetLODs().Any(a => a.renderers.Contains(filter.GetComponent<Renderer>())) &&
                        !parentLODGroup.GetLODs()[0].renderers.Contains(filter.GetComponent<Renderer>()))
                    {
                        _filters.Remove(filter);
                        continue;
                    }
                }

                //Disabler, do not combine
                var disabler = filter.GetComponentInParent<RandomObjectDisabler>();
                if (disabler != null)
                {
                    _filters.Remove(filter);
                    continue;
                }
            }
        }

        private void CreateLODGroup()
        {
            var objFadeDitherLODGroup = _prefabInstance.GetComponent<FadeDitherOpaqueLOD>();
            if (objFadeDitherLODGroup == null)
            {
                objFadeDitherLODGroup = _prefabInstance.gameObject.AddComponent<FadeDitherOpaqueLOD>();
            }

            //create a parent for the combined model(s)
            var combinedParent = new GameObject("Combined");
            combinedParent.transform.SetParent(_prefabInstance.transform);
            _meshCombinerObject.transform.SetParent(combinedParent.transform);

            objFadeDitherLODGroup.SetLOD(1);

            //destroy existing lod group and create a new one using the combined mesh as LOD 0 and copying LOD 1, 2 . . . n to new combined LOD group
            var objLODGroups = _prefabInstance.GetComponentsInChildren<LODGroup>();
            if (objLODGroups.Length == 1)
            {
                var lodGroup = objLODGroups[0];
                var combinedLODGroup = T_ModelCombinerUtilities.CopyComponent(lodGroup, combinedParent) as LODGroup;
                if (lodGroup.lodCount > 1)
                {
                    var combinedLODS = combinedLODGroup.GetLODs();
                    combinedLODS[0].renderers = _meshCombiner.GetComponentsInChildren<Renderer>();

                    //set rends LOD 1+ enabled
                    for (int j = 1; j < combinedLODGroup.lodCount; j++)
                    {
                        var lod = combinedLODS[j];
                        foreach (var rend in lod.renderers)
                        {
                            rend.enabled = true;

                            //remove rend from fade dither objs since it's part of the other LOD group now
                            _renderers.Remove(rend);
                        }
                    }

                    combinedLODGroup.SetLODs(combinedLODS);

                    if (_destroyCombinedChildren)
                    {
                        //destroy original LOD group
                        Object.DestroyImmediate(lodGroup);
                    }
                }
            }

            objFadeDitherLODGroup.SetFadeDitherRenderersRenderers(_renderers);
            objFadeDitherLODGroup.SetCombinedGroupObject(combinedParent);
        }

        private void DeleteCachedMeshes()
        {
#if UNITY_EDITOR

            //delete cached mesh assets (combined above)
            foreach (var cachedMesh in _cachedMeshPaths)
            {
                var assetAtPath = AssetDatabase.LoadAssetAtPath<Mesh>(cachedMesh);
                if (assetAtPath == null) continue;

                AssetDatabase.DeleteAsset(cachedMesh);
            }

#endif
        }

        private void CombineLODGroupsForNestedPrefabs()
        {
#if UNITY_EDITOR

            var lodGroups = _prefabInstance.GetComponentsInChildren<LODGroup>();
            var lodGroupsToCombine = new Dictionary<string, List<LODGroup>>();

            //collect all LOD groups that are shared between prefab instances
            foreach (var parentLODGroup in lodGroups)
            {
                //use name as identifier to group with other LOD groups
                var idString = parentLODGroup.gameObject.name.Split('(').First();

                //remove white space (e.g. "NAME (1)" splits to "NAME ")
                idString = Regex.Replace(idString, @"\s+", "");

                if (!lodGroupsToCombine.TryGetValue(idString, out var lodGroupsForPrefab))
                {
                    lodGroupsForPrefab = new List<LODGroup>();
                    lodGroupsToCombine.Add(idString, lodGroupsForPrefab);
                }

                lodGroupsForPrefab.Add(parentLODGroup);
            }

            if (lodGroupsToCombine.Any())
            {
                //change folder path to name of asset to store all lod group meshes
                _folderPath += "/" + _prefabInstance.name;
            }

            //combine LODs across prefab instances
            foreach (var lodGroupGroup in lodGroupsToCombine.Values)
            {
                var firstLODGroup = lodGroupGroup[0];

                //use first LOD group as combined to make use of LOD group settings
                var combinedLODGameObject = firstLODGroup.gameObject;

                var firstLODGroupLODs = firstLODGroup.GetLODs();

                //collect all filters in each lod group
                var lods = new LOD[firstLODGroup.lodCount];
                for (int j = 0; j < firstLODGroup.lodCount; j++)
                {
                    //move all impostors to new obj under combined LOD group game object to avoid destruction
                    if (firstLODGroupLODs[j].renderers.Any(a => T_ModelCombinerUtilities.IgnoreCombineMesh(a, true)))
                    {
                        var ignoredLODObj = new GameObject($"Combined {firstLODGroup.name} LOD {j}");
                        ignoredLODObj.transform.SetParent(combinedLODGameObject.transform);

                        var rends = new List<Renderer>();
                        foreach (var lodGroup in lodGroupGroup)
                        {
                            foreach (var rend in lodGroup.GetLODs()[j].renderers)
                            {
                                var worldScale = rend.transform.lossyScale;
                                var position = rend.transform.position;
                                var rotation = rend.transform.rotation;

                                //create copy since we cannot move prefab children
                                var rendCopy = GameObject.Instantiate(rend, ignoredLODObj.transform);

                                if (_destroyCombinedChildren)
                                {
                                    //destroy immediate since we're moving ALL impostors, including the one that isn't destroyed
                                    Object.DestroyImmediate(rend.gameObject);
                                }

                                rendCopy.transform.localScale = worldScale;
                                rendCopy.transform.position = position;
                                rendCopy.transform.rotation = rotation;

                                rends.AddRange(rendCopy.GetComponentsInChildren<Renderer>());
                            }
                        }

                        //update lod with combined mesh renderer
                        var ignoredLODOnIndex = firstLODGroupLODs[j];
                        ignoredLODOnIndex.renderers = rends.ToArray();
                        lods[j] = ignoredLODOnIndex;

                        continue;
                    }

                    var lodCombinerObject = new GameObject($"Combined {firstLODGroup.name} LOD {j}");
                    lodCombinerObject.transform.SetParent(combinedLODGameObject.transform);
                    var lodGroupMeshCombiner =
                        T_ModelCombinerUtilities.CreateAndInitializeMeshCombiner(lodCombinerObject, new List<MeshFilter>(),
                            _destroyCombinedChildren, _createLODGroup, _folderPath, _generateUVMap);

                    //collect all filters at LOD j on each shared prefab object
                    var lodFilters = new List<MeshFilter>();
                    foreach (var lodGroup in lodGroupGroup)
                    {
                        var lodGroupLODs = lodGroup.GetLODs();
                        var lodGroupLOD = lodGroupLODs[j];
                        var newRends = new List<Renderer>();

                        for (int k = 0; k < lodGroupLOD.renderers.Length; k++)
                        {
                            var rend = lodGroupLOD.renderers[k];

                            //potentially destroyed by parent if child
                            if (rend == null) continue;

                            //move filter under lod combiner
                            var rendCopy = Object.Instantiate(rend.gameObject, lodCombinerObject.transform,
                                true);
                            lodFilters.Add(rendCopy.GetComponent<MeshFilter>());
                            newRends.AddRange(rendCopy.GetComponentsInChildren<Renderer>());

                            if (_destroyCombinedChildren)
                            {
                                Object.DestroyImmediate(rend.gameObject);
                            }
                        }

                        lodGroupLOD.renderers = newRends.ToArray();
                        lodGroupLODs[j] = lodGroupLOD;
                        lodGroup.SetLODs(lodGroupLODs);
                    }

                    //insert mesh filter because combiner expects GetComponentsInChildren, which includes combiner
                    lodFilters.Insert(0, lodGroupMeshCombiner.GetComponent<MeshFilter>());

                    //combine lod meshes
                    lodGroupMeshCombiner.CombineMeshes(true, lodFilters.ToArray());
                    var lodGroupMeshCombinerSharedMesh =
                        lodGroupMeshCombiner.GetComponent<MeshFilter>().sharedMesh;
                    if (lodGroupMeshCombinerSharedMesh != null &&
                        lodGroupMeshCombinerSharedMesh.vertexCount > 0)
                    {
                        //save combined mesh
                        MeshCombinerUtilities.SaveCombinedMesh(
                            lodGroupMeshCombinerSharedMesh, _folderPath,
                            out var meshPath, out var createdFolderPath, false, true);
                        AddAssetPath(meshPath, createdFolderPath);

                        //update lod with combined mesh renderer
                        var lodOnFirstGroupAtIndex = firstLODGroupLODs[j];
                        lodOnFirstGroupAtIndex.renderers = new[] { lodCombinerObject.GetComponent<Renderer>() };
                        lods[j] = lodOnFirstGroupAtIndex;

                        _didCombineLODs = true;
                    }
                    else
                    {
                        Object.DestroyImmediate(lodGroupMeshCombiner.GetComponent<Renderer>());
                        Object.DestroyImmediate(lodGroupMeshCombiner.GetComponent<MeshFilter>());
                    }
                    
                    //remove the combiner script
                    Object.DestroyImmediate(lodGroupMeshCombiner);
                }

                //update LODS on first LOD group (the one we're using)
                firstLODGroup.SetLODs(lods);

                //move components (e.g. colliders)
                for (int j = 1; j < lodGroupGroup.Count; j++)
                {
                    //get all other comps and add to first group (copy because prefab)
                    var otherComps = lodGroupGroup[j].GetComponentsInChildren<Component>()
                                                     .Where(a => a.gameObject != lodGroupGroup[j].gameObject &&
                                                                 a.GetType() != typeof(Transform) &&
                                                                 
                                                                 //in case _destroyCombinedChildren is false, we don't want to copy instantiated objs
                                                                 a.GetType() != typeof(MeshFilter) &&
                                                                 a.GetType() != typeof(MeshRenderer));

                    foreach (var otherComp in otherComps)
                    {
                        var compCopy = Object.Instantiate(otherComp.gameObject, firstLODGroup.transform, true);
                    }

                    if (_destroyCombinedChildren)
                    {
                        Object.DestroyImmediate(lodGroupGroup[j].gameObject);
                    }
                }
            }

            //get filters again since existing may have been destroyed
            _filters = _prefabInstance.GetComponentsInChildren<MeshFilter>()
                                      .Where(a => a.sharedMesh != null).ToList();

#endif
        }

        private void CombineLODMeshesWithinEachNonPrefabLODGroup()
        {
#if UNITY_EDITOR

            var lodGroups = _prefabInstance.GetComponentsInChildren<LODGroup>();

            foreach (var lodGroup in lodGroups)
            {
                //ignore if LOD is prefab (combined below with other nested prefabs)
                var prefab = PrefabUtility.GetCorrespondingObjectFromOriginalSource(lodGroup.gameObject);
                if (prefab != null) continue;

                var lods = new LOD[lodGroup.lodCount];

                //combine each mesh in each LOD
                for (int j = 0; j < lodGroup.lodCount; j++)
                {
                    var eLODS = lodGroup.GetLODs();
                    var lod = eLODS[j];

                    //don't attempt to combine if only 1 or 0 renderers
                    if (lod.renderers.Length <= 1 ||

                        //cannot combine impostors
                        lod.renderers.Any(a => T_ModelCombinerUtilities.IgnoreCombineMesh(a, true)))
                        continue;

                    var ignoredRenderers = lod.renderers
                                              //ignore shared renderers
                                              .Where(a => eLODS.Count(b => b.renderers.Contains(a)) > 1);

                    var lodFilters = lod.renderers
                                        .Select(a => a.GetComponent<MeshFilter>())
                                        .Where(a => a != null).ToList();
                    var lodCombinerObject = new GameObject($"Combined Mesh LOD {j}");
                    lodCombinerObject.transform.SetParent(lodGroup.transform);

                    var lodGroupMeshCombiner =
                        T_ModelCombinerUtilities.CreateAndInitializeMeshCombiner(lodCombinerObject, new List<MeshFilter>(),
                            _destroyCombinedChildren, _createLODGroup, _folderPath, _generateUVMap);

                    //insert mesh filter because combiner expects GetComponentsInChildren, which includes combiner
                    lodFilters.Insert(0, lodGroupMeshCombiner.GetComponent<MeshFilter>());
                    lodGroupMeshCombiner.CombineMeshes(true, lodFilters.ToArray());

                    var lodGroupMeshCombinerSharedMesh =
                        lodGroupMeshCombiner.GetComponent<MeshFilter>().sharedMesh;

                    if (lodGroupMeshCombinerSharedMesh != null &&
                        lodGroupMeshCombinerSharedMesh.vertexCount > 0)
                    {
                        //save combined mesh
                        MeshCombinerUtilities.SaveCombinedMesh(lodGroupMeshCombinerSharedMesh, _folderPath,
                            out var meshPath, out var createdFolderPath, false, true);
                        
                        //save temp mesh for next step combination (deleted later)
                        if (_combineLODGroupsForNestedPrefabs &&
                            !string.IsNullOrEmpty(meshPath))
                        {
                            _cachedMeshPaths.Add(meshPath);
                        }
                        else
                        {
                            AddAssetPath(meshPath, createdFolderPath);
                        }
                    }
                    else
                    {
                        Object.DestroyImmediate(lodGroupMeshCombiner.GetComponent<Renderer>());
                        Object.DestroyImmediate(lodGroupMeshCombiner.GetComponent<MeshFilter>());
                    }

                    //add the combined renderer to the lod
                    var rends = new List<Renderer>() { lodGroupMeshCombiner.GetComponent<Renderer>() };
                    rends.AddRange(ignoredRenderers);
                    lod.renderers = rends.ToArray();

                    //update lod
                    lods[j] = lod;

                    //remove the combiner script
                    Object.DestroyImmediate(lodGroupMeshCombiner);

                    _didCombineLODs = true;
                }

                //update LODS
                lodGroup.SetLODs(lods);
            }

            //get filters again since existing may have been destroyed
            _filters = _prefabInstance.GetComponentsInChildren<MeshFilter>()
                                      .Where(a => a.sharedMesh != null).ToList();

#endif
        }

        private void AddAssetPath(string assetPath, string createdFolderPath)
        {
            if (!string.IsNullOrEmpty(assetPath))
            {
                _assetPaths.Add(assetPath);
            }

            if (!string.IsNullOrEmpty(createdFolderPath))
            {
                _folderPaths.Add(createdFolderPath);
            }
        }

        private void DestroyUnnecessaryObjectsAndScripts()
        {
            if (_destroyCombinedChildren)
            {
                //get children bottom up
                var children = _meshCombiner.GetComponentsInChildren<Transform>();
                children = children.Reverse().ToArray();

                //randomizer (note: randomizer is only used for the root. Only one is needed)
                var hasRandomizer = false;

                //destroy all unnecessary game objects (i.e. destroyed mesh parents without components)
                foreach (var childTrans in children)
                {
                    //ignore inactive game objects and parents
                    if (!childTrans.gameObject.activeInHierarchy ||
                        childTrans.childCount > 0) continue;

                    var canDestroy = true;
                    //ignore if transform has a component
                    foreach (var comp in childTrans.GetComponents<Component>())
                    {
                        var compType = comp.GetType();
                        if (compType == typeof(Transform)) continue;

                        //note: randomizer is only used for the root. Only one is needed
                        if (compType == typeof(RandomizeResourceScale))
                        {
                            if (hasRandomizer)
                            {
                                continue;
                            }

                            hasRandomizer = true;
                        }

                        canDestroy = false;
                        break;
                    }

                    if (canDestroy)
                    {
                        Object.DestroyImmediate(childTrans.gameObject);
                    }
                }
            }

            //REMOVE SCRIPTS

            //include inactive
            var scriptChildren = _meshCombiner.GetComponentsInChildren<Transform>(true);

            foreach (var childTrans in scriptChildren)
            {
#if GPU_INSTANCER
                //GPU instancer is not used in resources
                var gpuInstancerPrefabScript = childTrans.gameObject.GetComponent<GPUInstancerPrefab>();
                if (gpuInstancerPrefabScript != null)
                {
                    Object.DestroyImmediate(gpuInstancerPrefabScript);
                }
#endif

                //GPU instancer is not used in resources
                var ignoreScript = childTrans.gameObject.GetComponent<T_IgnoreThisDuringModelCombine>();
                if (ignoreScript != null)
                {
                    Object.DestroyImmediate(ignoreScript);
                }
            }
        }
    }
}
#endif
