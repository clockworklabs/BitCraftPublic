using System.Collections.Generic;
using BitCraft;
using UnityEngine;
using Object = UnityEngine.Object;
using System.Collections;
using BitCraft.IconsTool;
using System.Linq;

public class Feature : IOutline
{
    public FeatureEntity FeatureEntity
    {
        get
        {
            if (_model == null)
            {
                CreateModelInstance();
            }

            return _featureEntity;
        }

        private set => _featureEntity = value;
    }

    private BitCraft.VFX.ParticleCategory _particleCategory;

    /// <summary>Which "Disable Particles" setting hides this feature's ambient particles. Set before SetPrefab.</summary>
    public BitCraft.VFX.ParticleCategory ParticleCategory
    {
        get => _particleCategory;
        set
        {
            _particleCategory = value;
            TagParticleCategory();
        }
    }

    private void TagParticleCategory()
    {
        // Most models have no particles; skipping them keeps thousands of resources from each getting a component.
        if (_model != null && BitCraft.VFX.ParticleCategoryGroup.PrefabHasEffects(ModelPrefab))
        {
            BitCraft.VFX.ParticleCategoryGroup.Tag(_model, _particleCategory);
        }
    }

    public GameObject Model
    {
        get
        {
            if (_model == null)
            {
                CreateModelInstance();
            }

            return _model;
        }
    }

    public CombatCanvas CombatCanvas
    {
        get
        {
            CreateRootInstance();
            if (_combatCanvas == null)
            {
                _combatCanvas = FeatureManager.GetCombatCanvas(_root.transform);
            }

            return _combatCanvas;
        }

        private set => _combatCanvas = value;
    }

    public Canvas Canvas
    {
        get
        {
            CreateRootInstance();
            if (_canvas == null)
            {
                _canvas = FeatureManager.GetCanvas(_root.transform);
            }

            return _canvas;
        }

        private set => _canvas = value;
    }

    public TextMesh Label
    {
        get
        {
            CreateRootInstance();
            if (_label == null)
            {
                _label = FeatureManager.GetLabel(_root.transform);
            }

            return _label;
        }

        private set => _label = value;
    }

    public GameObject FootprintNode
    {
        get;
        set;
    } = null;

    public GameObject ModelPrefab
    {
        get;
        private set;
    }

    public ulong EntityId
    {
        get;
        set;
    }

    public float LastHealth
    {
        get;
        set;
    }

    private GameObject _model;
    private FeatureEntity _featureEntity;
    private CombatCanvas _combatCanvas;
    private Canvas _canvas;
    private TextMesh _label;
    private Vector3 _originalScale;
    private Renderer[] _renderers;

    // The root object for the hierarchy, this holds all renderers, colliders, etc. for the entire feature. The
    // root is only created if there is something that requires GameObjects to be present in the scene.
    private GameObject _root;

    // Transformations for building the local transform, these only matter if
    // there is no root.
    private readonly LightweightTransform _rootTransform;
    private readonly LightweightTransform _modelTransform;
    private List<Collider> _instancedColliders;

    private bool _isDespawning;

    public bool OutlineRendersThroughGeometry => _isWaterFeature; // Fish should ignore depth-testing with water.
    private bool _isWaterFeature;

    public Feature()
    {
        _rootTransform = LightweightTransform.Get();
        _modelTransform = LightweightTransform.Get();
        _modelTransform.SetParent(_rootTransform);
    }

    public void SetPrefab(Vector3 rootPosition, GameObject prefab, bool gpuInstance, bool spawnColliders)
    {
        SetRootPosition(rootPosition);
        ModelPrefab = prefab;
        CreateModelInstance();

        // Apply random height from the prefab - this also needs to affect instances
        // TODO: Allow randomizers to affect specific children of the hierarchy, not just the root
        var randomizer = ModelPrefab.GetComponentInChildren<RandomizeResourceScale>();
        if (randomizer != null)
        {
            randomizer.ApplyRandom(rootPosition, _modelTransform);
        }

        // if its not instanced, call the water level script on the instanced prefab
        if (_model != null)
        {
            foreach (var waterLevel in _model.GetComponentsInChildren<PlaceAtWaterLevel>())
            {
                waterLevel.Apply(this);
                _isWaterFeature = true;
            }
        }
        else
        {
            var waterLevel = ModelPrefab.GetComponentInChildren<PlaceAtWaterLevel>();
            if (waterLevel != null)
            {
                waterLevel.Apply(this);
                _modelTransform.localPosition.y = waterLevel.transform.localPosition.y - _modelTransform.Parent.localPosition.y;
                _isWaterFeature = true;
            }
        }

    }

    void SpawnColliders()
    {
        var colliders = ModelPrefab.GetComponentsInChildren<CapsuleCollider>(true);
        _instancedColliders = new List<Collider>(colliders.Length);
        foreach (var collider in colliders)
        {
            // Small issue: We want to skip grass colliders, so find them and skip them
            var checkTransform = collider.transform.parent;
            var grass = false;
            while (checkTransform != null)
            {
                // we want to skip [Gg]rass colliders
                if (checkTransform.name.Contains("rass"))
                {
                    grass = true;
                    break;
                }

                checkTransform = checkTransform.parent;
            }

            if (grass)
            {
                continue;
            }

            CreateRootInstance();
            var copyTransform = collider.transform;
            var newColliderGO = new GameObject("CapsuleCollider");
            newColliderGO.transform.parent = _root.transform;
            newColliderGO.transform.localPosition = copyTransform.localPosition;
            newColliderGO.transform.localRotation = copyTransform.localRotation;
            newColliderGO.transform.localScale = copyTransform.localScale;
            newColliderGO.layer = collider.gameObject.layer;
            var newCollider = newColliderGO.AddComponent<CapsuleCollider>();
            newCollider.center = collider.center;
            newCollider.direction = collider.direction;
            newCollider.height = collider.height;
            newCollider.radius = collider.radius;
            newCollider.sharedMaterial = collider.sharedMaterial;
            _instancedColliders.Add(newCollider);
        }
    }

    void CreateRootInstance()
    {
        if (_root != null)
        {
            return;
        }

        _root = RootPool.Count > 0 ? RootPool.Pop() : new GameObject();
        _root.name = ModelPrefab.name;
        _root.transform.parent = FeatureManager.FeatureRoot.transform;
        _rootTransform.ApplyTo(_root.transform);
    }

    /// <summary>
    /// This should be called before this feature is interacted with.
    /// </summary>
    void CreateModelInstance()
    {
        if (_model != null)
        {
            return;
        }
        DestroyColliders();

        CreateRootInstance();
        _model = GetPooledObject(ModelPrefab);
        _originalScale = _model.transform.localScale;
        FeatureEntity = _model.GetOrAddComponent<FeatureEntity>();
        FeatureEntity.EntityId = EntityId;
        _model.transform.parent = _root.transform;
        _model.transform.localPosition = Vector3.zero;
        _modelTransform.Combine(_model.transform);
        _model.SetActive(true);
        TagParticleCategory();
        _renderers = _model.GetComponentsInChildren<Renderer>(true);
        // Components like PrefabRandomizer might spawn additional meshes on Start(), so just refresh the list.
        SharedGameObject.Instance.StartCoroutine(RefreshRenderersListNextFrame());
    }

    private IEnumerator RefreshRenderersListNextFrame()
    {
        yield return null;

        if (_model != null)
        {
            _renderers = _model.GetComponentsInChildren<Renderer>(true);
        }
    }

    private void DestroyColliders()
    {
        if (_instancedColliders != null)
        {
            foreach (var collider in _instancedColliders)
            {
                Object.Destroy(collider.gameObject);
            }
            _instancedColliders = null;
        }
    }

    public void DestroyFeature(bool dontReturnToPool = false)
    {
        LightweightTransform.Release(_rootTransform);
        if (_combatCanvas != null)
        {
            FeatureManager.ReturnCombatCanvas(_combatCanvas);
        }

        if (_canvas != null)
        {
            FeatureManager.ReturnCanvas(_canvas);
        }

        if (_label != null)
        {
            FeatureManager.ReturnLabel(_label);
        }

        if (_root != null)
        {
            if (dontReturnToPool)
            {
                GameObject.Destroy(_root);
            }
            else
            {
                ReturnObjectsToPool();
            }
        }
    }

    public void ShowHealthbar(float health, float maxHealth)
    {
        CombatCanvas.gameObject.SetActive(true);
        UpdateHealthbar(health, maxHealth);
    }

    public void ShowShield(float shield, float MaxSupplies)
    {
        CombatCanvas.gameObject.SetActive(true);
        UpdateShieldbar(shield, MaxSupplies);
    }


    public void UpdateHealthbar(float health, float maxHealth)
    {
        CombatCanvas.sliderValue = Mathf.RoundToInt(health);
        CombatCanvas.sliderMax = Mathf.RoundToInt(maxHealth);
        CombatCanvas.UpdateSlider(Color.white);
    }

    public void UpdateShieldbar(float shield, float MaxSupplies)
    {
        CombatCanvas.sliderValue = Mathf.RoundToInt(shield);
        CombatCanvas.sliderMax = Mathf.RoundToInt(MaxSupplies);
        CombatCanvas.UpdateSlider((Color.blue + Color.white) / 2);
    }


    public void HideHealthbar()
    {
        if (_combatCanvas != null)
        {
            _combatCanvas.gameObject.SetActive(false);
        }
    }

    public Vector3 GetRootPosition()
    {
        if (_root != null)
        {
            return _root.transform.position;
        }

        return _rootTransform.localPosition;
    }

    public void SetRootPosition(Vector3 position)
    {
        _rootTransform.localPosition = position;
        if (_root != null)
        {
            _root.transform.localPosition = position;
        }

    }

    public void SetRootRotation(Quaternion rotation)
    {
        _rootTransform.localRotation = rotation;
        if (_root != null)
        {
            _root.transform.localRotation = rotation;
        }

    }

    public Matrix4x4 GetModelTransform()
    {
        if (_model != null)
        {
            return _model.transform.localToWorldMatrix;
        }

        return _modelTransform.GetLocalToWorldMatrix();
    }

    public Matrix4x4 GetRootTransform()
    {
        if (_root != null)
        {
            return _root.transform.localToWorldMatrix;
        }

        return _rootTransform.GetLocalToWorldMatrix();
    }

    public Renderer[] GetRenderers()
    {
        return _renderers;
    }

    public void WillDespawn(bool animateDeath)
    {
        if (animateDeath)
        {
            // Play death animation then delete
            BitCraft.VFX.FeatureDestroyAnimator.Instance.Take(this);
        }
        else if (!_isDespawning)
        {
            // Delete right away
            _isDespawning = true;
            DestroyFeature();
        }
    }

    #region GameObject Pool
    class PrefabPoolInstance
    {
        public Stack<GameObject> Pool;
        public int LastAccessedFrame;
    }

    private const int MAX_TOTAL_OBJECTS_IN_POOL = 1000;
    private const int MAX_INSTANCES_OF_OBJECT_IN_POOL = 30;
    private const int MAX_ROOT_OBJECTS_IN_POOL = 1000;

    private static Stack<GameObject> RootPool = new Stack<GameObject>(256);
    private static Dictionary<GameObject, PrefabPoolInstance> PrefabPools = new Dictionary<GameObject, PrefabPoolInstance>(128);
    private static int ObjectsInPool;
    private static Transform _PoolRootTransform;
    private static Transform PoolRootTransform
    {
        get
        {
            if (_PoolRootTransform == null)
            {
                var go = new GameObject("Feature Pool");
                Object.DontDestroyOnLoad(go);
                go.SetActive(false);
                _PoolRootTransform = go.transform;
            }
            return _PoolRootTransform;
        }
    }

    private static GameObject GetPooledObject(GameObject prefab)
    {
        if (PrefabPools.TryGetValue(prefab, out var pool))
        {
            pool.LastAccessedFrame = Time.frameCount;
            if (pool.Pool.Count > 0)
            {
                ObjectsInPool--;
                return pool.Pool.Pop();
            }
        }
        return GameObject.Instantiate(prefab);
    }

    private void ReturnObjectsToPool()
    {
        if (RootPool.Count < MAX_ROOT_OBJECTS_IN_POOL)
        {
            RootPool.Push(_root);
            _root.transform.parent = PoolRootTransform;
        }
        else
        {
            GameObject.Destroy(_root);
        }
        _root = null;

        if (!PrefabPools.TryGetValue(ModelPrefab, out var pool))
        {
            pool = new PrefabPoolInstance();
            pool.Pool = new Stack<GameObject>(32);
            PrefabPools.Add(ModelPrefab, pool);
        }
        if (pool.Pool.Count < MAX_INSTANCES_OF_OBJECT_IN_POOL)
        {
            DestroyColliders();
            pool.Pool.Push(Model);
            Model.transform.localScale = _originalScale;
            Model.transform.parent = PoolRootTransform;
            ObjectsInPool++;
        }
        else
        {
            GameObject.Destroy(Model);
        }
        _model = null;

        if (ObjectsInPool > MAX_TOTAL_OBJECTS_IN_POOL)
        {
            //Delete oldest-accessed pools
            var oldestAccessedObjects = PrefabPools.Select(a => (a.Key, a.Value.LastAccessedFrame)).ToList();
            oldestAccessedObjects.Sort((a, b) => a.LastAccessedFrame - b.LastAccessedFrame);
            for (int i = 0; i < oldestAccessedObjects.Count; i++)
            {
                var prefab = oldestAccessedObjects[i].Key;
                pool = PrefabPools[prefab];
                PrefabPools.Remove(prefab);
                foreach (var go in pool.Pool)
                {
                    GameObject.Destroy(go);
                }
                ObjectsInPool -= pool.Pool.Count;
                pool.Pool.Clear();
                if (ObjectsInPool < MAX_TOTAL_OBJECTS_IN_POOL)
                {
                    break;
                }
            }
        }

        //        #region Sanity check
        //#if UNITY_EDITOR
        //        if (++SanityCheckCounter % 1000 == 0)
        //        {
        //            Debug.LogError("Sanity check");
        //            SanityCheckCounter = 0;
        //            int count = PrefabPools.Select(a => a.Value.Pool.Count).Sum();
        //            Debug.Assert(count == ObjectsInPool, $"There are {count} objects in pool, but we expect there to be {ObjectsInPool}");
        //        }
        //#endif
        //        #endregion
    }

    //#if UNITY_EDITOR
    //    private static int SanityCheckCounter;
    //#endif

    //public static void LogPoolStats()
    //{
    //    System.Text.StringBuilder sb = new System.Text.StringBuilder(1024);
    //    sb.AppendLine("Feature pool stats:");
    //    foreach (var prefab in PrefabPools)
    //    {
    //        sb.AppendLine($"{prefab.Key.name} - {prefab.Value.Pool.Count}");
    //    }
    //    Debug.LogError(sb.ToString());
    //}
    #endregion

    public static void ClearPools()
    {
        while (RootPool.Count > 0)
        {
            GameObject.Destroy(RootPool.Pop());
        }

        foreach (var prefabPool in PrefabPools.Values)
        {
            foreach (var pooledObject in prefabPool.Pool)
            {
                GameObject.Destroy(pooledObject);
            }
            prefabPool.Pool.Clear();
        }

        PrefabPools.Clear();
        ObjectsInPool = 0;

        if (_PoolRootTransform != null)
        {
            GameObject.Destroy(_PoolRootTransform.gameObject);
            _PoolRootTransform = null;
        }

    }
}