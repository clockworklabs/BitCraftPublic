using System.Collections.Generic;
using UnityEngine;
using BitCraft.Spacetime;
using BitCraft;

public class HexTerrainColliderManager
{
    private static readonly Vector3 ColliderSize = new(HexMetrics.TerrainInnerRadius * 2, 1f, HexMetrics.TerrainOuterRadius);
    private static readonly LayerMask TerrainLayer = LayerMask.NameToLayer("Terrain");

    private readonly Dictionary<LargeHexTile, HexagonCollider> _colliderByLargeHexTile;
    private readonly Queue<HexagonCollider> _availableColliders;
    private readonly GameObject[] _colliderParents;

    #region Constructor

    public HexTerrainColliderManager(int capacity, Transform parent)
    {
        _colliderParents = new GameObject[3];
        _colliderByLargeHexTile = new Dictionary<LargeHexTile, HexagonCollider>(capacity);
        _availableColliders = new Queue<HexagonCollider>(capacity);

        CreateColliderParents(parent);

        for (var i = 0; i < capacity; i++)
        {
            _availableColliders.Enqueue(CreateHexagonCollider());
        }
    }

    private void CreateColliderParents(Transform parent)
    {
        for (var i = 0; i < 3; i++)
        {
            var colliderParent = new GameObject($"Colliders rotated {i * 60} degrees");
            colliderParent.transform.SetParent(parent);
            colliderParent.transform.localRotation = Quaternion.Euler(0f, i * 60f, 0f);
            colliderParent.layer = TerrainLayer;

            _colliderParents[i] = colliderParent;
        }
    }

    #endregion

    #region Private Methods

    private HexagonCollider CreateHexagonCollider()
    {
        var boxColliders = new BoxCollider[3];

        for (var i = 0; i < 3; i++)
        {
            var boxCollider = _colliderParents[i].AddComponent<BoxCollider>();
            boxCollider.size = ColliderSize;

            boxColliders[i] = boxCollider;
        }

        return new HexagonCollider(boxColliders);
    }

    #endregion

    #region Public Methods

    public void AddCollider(LargeHexTile largeHexTile, float elevation, float height)
    {
        if (!_availableColliders.TryDequeue(out var hexagonCollider))
        {
            hexagonCollider = CreateHexagonCollider();
        }

        var position = largeHexTile.ToCenterPosition(elevation + height / 2f);
        var size = ColliderSize;
        size.y = height;

        hexagonCollider.Enable(position, size);

        _colliderByLargeHexTile.Add(largeHexTile, hexagonCollider);
    }

    public void RemoveCollider(LargeHexTile largeHexTile)
    {
        if (!_colliderByLargeHexTile.TryGetValue(largeHexTile, out var hexagonCollider))
        {
            return;
        }

        hexagonCollider.Disable();

        _availableColliders.Enqueue(hexagonCollider);
        _colliderByLargeHexTile.Remove(largeHexTile);
    }

    public void ClearColliders()
    {
        foreach (var (_, hexagonCollider) in _colliderByLargeHexTile)
        {
            hexagonCollider.Disable();
            _availableColliders.Enqueue(hexagonCollider);
        }

        _colliderByLargeHexTile.Clear();
    }

    public void AddFloatingOriginOffset(Vector3 offset)
    {
        foreach (var hexagonCollider in _colliderByLargeHexTile.Values)
        {
            hexagonCollider.AddFloatingOriginOffset(offset);
        }
    }

    #endregion

    #region Inner Class

    private struct HexagonCollider
    {
        private readonly BoxCollider[] _boxColliders;

        #region Constructor

        public HexagonCollider(BoxCollider[] boxColliders)
        {
            _boxColliders = boxColliders;
        }

        #endregion

        #region Public Methods

        public void Enable(Vector3 center, Vector3 size)
        {
            foreach (var boxCollider in _boxColliders)
            {
                boxCollider.center = boxCollider.transform.InverseTransformPoint(center);
                boxCollider.size = size;
                boxCollider.enabled = true;
            }
        }

        public void Disable()
        {
            foreach (var boxCollider in _boxColliders)
            {
                boxCollider.enabled = false;
            }
        }

        public void AddFloatingOriginOffset(Vector3 offset)
        {
            foreach (var boxCollider in _boxColliders)
            {
                boxCollider.center += boxCollider.transform.InverseTransformPoint(offset);
            }
        }

        #endregion
    }

    #endregion
}