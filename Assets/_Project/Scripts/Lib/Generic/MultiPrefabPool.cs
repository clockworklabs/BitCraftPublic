using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

public class MultiPrefabPool
{
    private readonly int _defaultCapacity;
    private readonly int _maxSize;
    private readonly Dictionary<GameObject, ObjectPool<GameObject>> _objectPoolByPrefab;
    private readonly Dictionary<GameObject, ObjectPool<GameObject>> _objectPoolByPrefabInstance;
    private readonly List<GameObject> _changedPrefabInstances;
    private readonly System.Action<GameObject> _newObjectCallback;

    #region Constructor

    public MultiPrefabPool(int defaultCapacity = 10, int maxSize = 1000, bool trackPrefabChanges = false, System.Action<GameObject> newObjectCallback = null)
    {
        _defaultCapacity = defaultCapacity;
        _maxSize = maxSize;
        _objectPoolByPrefab = new Dictionary<GameObject, ObjectPool<GameObject>>();
        _objectPoolByPrefabInstance = new Dictionary<GameObject, ObjectPool<GameObject>>(defaultCapacity);
        _newObjectCallback = newObjectCallback;

#if UNITY_EDITOR
        if (trackPrefabChanges)
        {
            _changedPrefabInstances = new List<GameObject>();
            UnityEditor.SceneManagement.PrefabStage.prefabSaving += OnPrefabSaving;
        }
#endif
    }

    #endregion

    #region Private Methods

    private void OnPrefabSaving(GameObject prefab)
    {
        ObjectPool<GameObject> objectPool = null;
        foreach (var kvp in _objectPoolByPrefab)
        {
            //For some reason the instanceID is different -.-
            if (kvp.Key.name == prefab.name)
            {
                objectPool = kvp.Value;
                break;
            }
        }

        if (objectPool == null)
        {
            return;
        }

        foreach (var kvp in _objectPoolByPrefabInstance)
        {
            if (kvp.Value == objectPool)
            {
                _changedPrefabInstances.Add(kvp.Key);
            }
        }
        foreach (var changedPrefabInstance in _changedPrefabInstances)
        {
            _objectPoolByPrefabInstance.Remove(changedPrefabInstance);
        }

        objectPool.Clear();
        _changedPrefabInstances.Clear();
    }

    private ObjectPool<GameObject> CreateObjectPool(GameObject prefab)
    {
        return new ObjectPool<GameObject>(() => CreatePrefabInstance(prefab),
                                                OnPrefabInstanceRetrieved,
                                                OnPrefabInstanceReleased,
                                                DestroyPrefabInstance,
                                                false,
                                                _defaultCapacity,
                                                _maxSize);
    }

    private GameObject CreatePrefabInstance(GameObject prefab)
    {
        var instance = Object.Instantiate(prefab);
        _newObjectCallback?.Invoke(instance);
        return instance;
    }

    private void OnPrefabInstanceRetrieved(GameObject prefabInstance)
    {
        prefabInstance.SetActive(true);
    }

    private void OnPrefabInstanceReleased(GameObject prefabInstance)
    {
        prefabInstance.SetActive(false);
    }

    private void DestroyPrefabInstance(GameObject prefabInstance)
    {
        _objectPoolByPrefabInstance.Remove(prefabInstance);

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            Object.DestroyImmediate(prefabInstance);
            return;
        }

        Object.Destroy(prefabInstance);
#else
        Object.Destroy(prefabInstance);
#endif
    }

    #endregion

    #region Public Methods

    public GameObject Get(GameObject prefab)
    {
        if (!_objectPoolByPrefab.TryGetValue(prefab, out var objectPool))
        {
            objectPool = CreateObjectPool(prefab);

            _objectPoolByPrefab.Add(prefab, objectPool);
        }

        var prefabInstance = objectPool.Get();
        _objectPoolByPrefabInstance.Add(prefabInstance, objectPool);

        return prefabInstance;
    }

    public void Release(GameObject prefabInstance)
    {
        if (_objectPoolByPrefabInstance.TryGetValue(prefabInstance, out var objectPool))
        {
            objectPool.Release(prefabInstance);
            _objectPoolByPrefabInstance.Remove(prefabInstance);
            return;
        }

        DestroyPrefabInstance(prefabInstance);
    }

    public void Clear()
    {
        foreach (var objectPool in _objectPoolByPrefab.Values)
        {
            objectPool.Clear();
        }

        _objectPoolByPrefab.Clear();
        _objectPoolByPrefabInstance.Clear();
    }

    public void Dispose()
    {
        Clear();

#if UNITY_EDITOR
        UnityEditor.SceneManagement.PrefabStage.prefabSaving -= OnPrefabSaving;
#endif
    }

    #endregion
}