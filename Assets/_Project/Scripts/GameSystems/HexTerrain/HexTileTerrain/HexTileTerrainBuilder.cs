using System;
using System.Collections;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using BitCraft.GameSystems.AssetManagement;
using BitCraft.Spacetime;
using BitCraft.VFX;
using SpacetimeDB;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace BitCraft.Tools
{
    public abstract class HexTileTerrainBuilder
    {
        public bool HasBeenBuilt => _columnsAndSideDecorationsByLargeHexTile.Count > 0;
        protected HexTerrainColliderManager HexTerrainColliderManager;

        private const int ColumnMatrixArrayCapacity = 1024;
        private const int DecorationMatrixArrayCapacity = 128;
        private const int PavementMatrixArrayCapacity = 64;
        private const int MaxMatrixUploadRanges = 4;
        private const float WaterfallThreshold = 5.0f;
        private static readonly HexDirection?[] SmallHexTileDirections = { null, HexDirection.Ne, HexDirection.E, HexDirection.Se, HexDirection.Sw, HexDirection.W, HexDirection.Nw, HexDirection.Ene, HexDirection.Wsw };

        private readonly Transform _terrainRoot;
        private readonly GameObject _fallbackHexTilePrefab;
        private readonly TerrainInstanceRenderer _renderer;
        protected TerrainInstanceRenderer Renderer => _renderer;
        private readonly Dictionary<GameObject, DynamicArray<Matrix4x4>> _matrixArrayByPrefab;
        private readonly Dictionary<LargeHexTile, List<HexTileObject>> _columnsAndSideDecorationsByLargeHexTile;
        private readonly Dictionary<SmallHexTile, HexTileObject> _topDecorationBySmallHexTile;
        private readonly Dictionary<SmallHexTile, HexTileObject> _pavementBySmallHexTile;
        private readonly Dictionary<LargeHexTile, GameObject> _fallbackHexTileByLargeHexTile;
        private readonly Dictionary<LargeHexTile, List<VfxInstance>> _waterfallsByLargeHexTile;
        private readonly ResourcePool<List<HexTileObject>> _columnsAndSideDecorationsListPool;
        private readonly Dictionary<GameObject, GameObject> _topDecorationPrototypes;
        private readonly int[] _directNeighborElevations = new int[6];
        private readonly Dictionary<Material, Material> _snowGrassVariants = new();
        private readonly Dictionary<Material, Material> _snowGrassOriginals = new();
        private bool _snowGrassMaterialsActive;

        private bool _isDirty;
        private int _topDecorationDensity;

        #region Constructor

        protected HexTileTerrainBuilder(TerrainInstanceRenderer renderer, Transform terrainRoot, GameObject fallbackHexTilePrefab)
        {
            _renderer = renderer;
            _terrainRoot = terrainRoot;
            _fallbackHexTilePrefab = fallbackHexTilePrefab;
            _matrixArrayByPrefab = new Dictionary<GameObject, DynamicArray<Matrix4x4>>();
            _columnsAndSideDecorationsByLargeHexTile = new Dictionary<LargeHexTile, List<HexTileObject>>();
            _topDecorationBySmallHexTile = new Dictionary<SmallHexTile, HexTileObject>();
            _pavementBySmallHexTile = new Dictionary<SmallHexTile, HexTileObject>();
            _fallbackHexTileByLargeHexTile = new Dictionary<LargeHexTile, GameObject>();
            _waterfallsByLargeHexTile = new Dictionary<LargeHexTile, List<VfxInstance>>();
            _columnsAndSideDecorationsListPool = new ResourcePool<List<HexTileObject>>(() => new List<HexTileObject>(25));
            _topDecorationPrototypes = new Dictionary<GameObject, GameObject>();
        }

        #endregion

        #region Private Methods

        private void GetDirectNeighborElevations(LargeHexTile largeHexTile, int[] directNeighborElevations, out int lowestNeighborElevation)
        {
            GetDirectNeighborElevations(largeHexTile, directNeighborElevations);

            lowestNeighborElevation = int.MaxValue;
            for (var i = 0; i < directNeighborElevations.Length; i++)
            {
                var elevation = directNeighborElevations[i];
                if (elevation != 0 & elevation < lowestNeighborElevation)
                {
                    lowestNeighborElevation = elevation;
                }
            }
        }

        private bool TryGetHexTileTemplate(LargeHexTile largeHexTile, int elevation, int height, out HexTileTemplate hexTileTemplate)
        {
            if (PillarShapingState.TryGetPillarIdAtLocation(largeHexTile, out var pillarOverrideId))
            {
                hexTileTemplate = PillarShapingDesc.GetHexTileTemplate(pillarOverrideId);
                return true;
            }

            if (TryGetBiome(largeHexTile, out var hexTerrainLayer))
            {
                return hexTerrainLayer.TryGetHexTileTemplate(largeHexTile, elevation, height, out hexTileTemplate);
            }

            hexTileTemplate = null;
            return false;
        }

        private void SpawnColumns(LargeHexTile largeHexTile, HexTileTemplate hexTileTemplate, Vector3 position, Quaternion rotation, int lowestNeighborElevation, int elevation)
        {
            var currentElevation = Mathf.Min(lowestNeighborElevation, elevation) - 9;

            while (currentElevation < elevation)
            {
                position.y = currentElevation;
                var currentVisibleElevation = elevation - currentElevation;

                var stackingColumn = hexTileTemplate.GetStackingColumn(currentVisibleElevation);
                if (stackingColumn != null)
                {
                    SpawnColumnOrSideDecoration(largeHexTile, stackingColumn.Prefab, position, rotation, Vector3.one);

                    currentElevation += stackingColumn.Height;
                    continue;
                }

                var scalingColumn = hexTileTemplate.GetScalingColumn(currentVisibleElevation);
                if (scalingColumn != null)
                {
                    var height = currentVisibleElevation > scalingColumn.HeightRange.y ? scalingColumn.HeightRange.y : currentVisibleElevation;
                    SpawnColumnOrSideDecoration(largeHexTile, scalingColumn.Prefab, position, rotation, new Vector3(1f, height, 1f));

                    currentElevation += height;
                    continue;
                }

                SpawnFallbackHexTile(largeHexTile, position, currentElevation, currentVisibleElevation);
                break;
            }
        }

        private void SpawnColumnOrSideDecoration(LargeHexTile largeHexTile, GameObject prefab, Vector3 position, Quaternion rotation, Vector3 scale,
            int initialMatrixCapacity = ColumnMatrixArrayCapacity)
        {
            var matrix = Matrix4x4.TRS(position, rotation, scale);
            var matrixArray = GetOrCreateMatrixArray(prefab, initialMatrixCapacity);
            var index = matrixArray.Add(matrix);
            var hexTileObject = new HexTileObject(matrixArray, index);

            if (!_columnsAndSideDecorationsByLargeHexTile.TryGetValue(largeHexTile, out var columnsAndSideDecorations))
            {
                columnsAndSideDecorations = _columnsAndSideDecorationsListPool.Get();
                _columnsAndSideDecorationsByLargeHexTile.Add(largeHexTile, columnsAndSideDecorations);
            }

            columnsAndSideDecorations.Add(hexTileObject);
        }

        private void SpawnTopDecorations(LargeHexTile largeHexTile, HexTileTemplate hexTileTemplate, Quaternion rotation, int elevation)
        {
            if (!hexTileTemplate.TryGetWeightedRandomTopDecoration(out var topDecoration))
            {
                return;
            }

            foreach (var direction in SmallHexTileDirections)
            {
                SpawnTopDecoration(largeHexTile, hexTileTemplate, rotation, elevation, topDecoration, direction);
            }
        }

        private void SpawnPaving(LargeHexTile largeHexTile)
        {
            foreach (var direction in SmallHexTileDirections)
            {
                var smallHexTile = direction.HasValue ? largeHexTile.CenterTile.Neighbor(direction.Value) : largeHexTile.CenterTile;

                if (TryGetPavement(smallHexTile, out var pavedTileState))
                {
                    SpawnPavement(smallHexTile, pavedTileState);
                }
            }
        }

        private void SpawnTopDecoration(LargeHexTile largeHexTile, HexTileTemplate hexTileTemplate, Quaternion rotation, int elevation, HexTileTemplate.TopDecoration topDecoration, HexDirection? direction)
        {
            if (_topDecorationDensity <= 0)
            {
                return;
            }

            var prefabPrototype = GetTopDecorationPrefabPrototype(hexTileTemplate, topDecoration, direction);

            if (prefabPrototype == null)
            {
                return;
            }

            var smallHexTile = direction.HasValue ? largeHexTile.CenterTile.Neighbor(direction.Value) : largeHexTile.CenterTile;
            if (TryGetPavement(smallHexTile, out _) || HasFootprint(smallHexTile) || (direction.HasValue && direction.Value.IsPointy() && IsUnevenOrSubmerged(smallHexTile)))
            {
                return;
            }

            var scale = prefabPrototype.transform.localScale;

            if (topDecoration.YScalingRange != Vector2.one)
            {
                scale.y *= Random.Range(topDecoration.YScalingRange.x, topDecoration.YScalingRange.y);
            }

            SpawnTopDecoration(smallHexTile, prefabPrototype, elevation, rotation, scale);
        }

        private GameObject GetTopDecorationPrefabPrototype(HexTileTemplate hexTileTemplate, HexTileTemplate.TopDecoration topDecoration, HexDirection? direction)
        {
            switch (direction)
            {
                case null:
                    return GetTopDecorationPrototype(topDecoration.CenterPrefab);
                case HexDirection.Ne:
                    return GetTopDecorationPrototype(topDecoration.NorthEastPrefab);
                case HexDirection.E:
                    return GetTopDecorationPrototype(topDecoration.EastPrefab);
                case HexDirection.Se:
                    return GetTopDecorationPrototype(topDecoration.SouthEastPrefab);
                case HexDirection.Sw:
                    return GetTopDecorationPrototype(topDecoration.SouthWestPrefab);
                case HexDirection.W:
                    return GetTopDecorationPrototype(topDecoration.WestPrefab);
                case HexDirection.Nw:
                    return GetTopDecorationPrototype(topDecoration.NorthWestPrefab);
                case HexDirection.Ene:
                case HexDirection.Wsw:
                    //Pick a random TopDecoration and then a random prefab for corner-tiles
                    if (!hexTileTemplate.TryGetWeightedRandomTopDecoration(out topDecoration))
                    {
                        return null;
                    }

                    direction = SmallHexTileDirections[Random.Range(0, 7)];

                    return GetTopDecorationPrefabPrototype(hexTileTemplate, topDecoration, direction);
                default:
                    return null;
            }
        }

        private GameObject GetTopDecorationPrototype(GameObject original)
        {
            if (original == null || !_renderer.IsValidPrototype(original))
            {
                return null;
            }

            if (!Application.isPlaying)
            {
                return original;
            }

            if (_topDecorationPrototypes.TryGetValue(original, out var prototype))
            {
                return prototype;
            }

            // A top-only prototype keeps terrain matrices and density independent of other uses of the prefab.
            prototype = _renderer.ClonePrototype(original);
            prototype.name = prototype.name.Replace("(Clone)", $" {_topDecorationDensity}%");
            prototype.SetActive(false);
            var farFraction = _topDecorationDensity / 100f;
            if (_topDecorationDensity < 100 && PruneTopDecorationLeaves(original, prototype))
            {
                // Multi-part clumps already lose leaves through Grass Density. Thin their far placements more gently.
                farFraction = Mathf.Lerp(farFraction, 1f, 0.5f);
            }

            _renderer.SetDistanceDensity(prototype, new Vector4(HexMetrics.InnerRadius, 1.5f * HexMetrics.OuterRadius, 100f, 300f), farFraction);
            _topDecorationPrototypes.Add(original, prototype);
            return prototype;
        }

        private bool PruneTopDecorationLeaves(GameObject original, GameObject prototype)
        {
            var leafNodes = FindLeafNodes(prototype.transform).ToList();
            var removedLeaves = Mathf.FloorToInt((100 - _topDecorationDensity) / 100f * leafNodes.Count);
            if (removedLeaves == 0)
            {
                return false;
            }

            var placementRandomState = Random.state;
            Random.InitState(original.GetHashCode());
            try
            {
                for (var i = 0; i < removedLeaves; i++)
                {
                    var randomIndex = Random.Range(0, leafNodes.Count);
                    Object.DestroyImmediate(leafNodes[randomIndex]);
                    leafNodes.RemoveAt(randomIndex);
                }
            }
            finally
            {
                Random.state = placementRandomState;
            }

            return true;

            static IEnumerable<GameObject> FindLeafNodes(Transform transform)
            {
                if (transform.childCount == 0)
                {
                    yield return transform.gameObject;
                }

                foreach (Transform child in transform)
                {
                    foreach (var leaf in FindLeafNodes(child))
                    {
                        yield return leaf;
                    }
                }
            }
        }

        private bool IsUnevenOrSubmerged(SmallHexTile smallHexTile)
        {
            var ((elevation1, waterLevel1), (elevation2, waterLevel2), (elevation3, waterLevel3)) = GetElevationAndWaterLevel(smallHexTile);

            return (elevation1 != elevation2) |
                   (elevation2 != elevation3) |
                   (elevation1 < waterLevel1) |
                   (elevation2 < waterLevel2) |
                   (elevation3 < waterLevel3);
        }

        private void SpawnTopDecoration(SmallHexTile smallHexTile, GameObject prefabPrototype, int elevation, Quaternion rotation, Vector3 scale)
        {
            var matrix = Matrix4x4.TRS(smallHexTile.ToCenterPosition(elevation), rotation, scale);
            var matrixArray = GetOrCreateMatrixArray(prefabPrototype, DecorationMatrixArrayCapacity);
            var index = matrixArray.Add(matrix);
            var hexTileObject = new HexTileObject(matrixArray, index);

            _topDecorationBySmallHexTile[smallHexTile] = hexTileObject;
        }

        private void SpawnSideDecorations(LargeHexTile largeHexTile, HexTileTemplate hexTileTemplate, Vector3 position, int[] directNeighborElevations, int elevation)
        {
            if (hexTileTemplate.SideDecorations == null || hexTileTemplate.SideDecorations.Length == 0)
            {
                return;
            }

            for (var i = 0; i < HexDirectionExtensions.Flat.Length; i++)
            {
                var hexDirection = HexDirectionExtensions.Flat[i];
                var height = elevation - directNeighborElevations[i];

                foreach (var sideDecoration in hexTileTemplate.SideDecorations)
                {
                    if (sideDecoration.Height > height)
                    {
                        continue;
                    }

                    for (var j = 0; j < GetAmountOfSideDecorationsToSpawn(sideDecoration, height); j++)
                    {
                        position.y = GetSideDecorationSpawnElevation(sideDecoration, elevation, height);
                        var rotation = Quaternion.Euler(0f, (int)hexDirection * 30 + 30, 0f);

                        SpawnSideDecoration(largeHexTile, sideDecoration, position, rotation);
                    }
                }
            }
        }

        private static int GetAmountOfSideDecorationsToSpawn(HexTileTemplate.SideDecoration sideDecoration, int height)
        {
            if (sideDecoration.ShouldAttemptSpawningOnce)
            {
                return sideDecoration.SpawnProbability switch
                {
                    0f => 0,
                    100f => 1,
                    _ => Random.Range(1f, 100f) <= sideDecoration.SpawnProbability ? 1 : 0
                };
            }

            return sideDecoration.SpawnDensity == 0f ? 0 : Mathf.RoundToInt(sideDecoration.SpawnDensity * (height / sideDecoration.Height));
        }

        private static float GetSideDecorationSpawnElevation(HexTileTemplate.SideDecoration sideDecoration, int elevation, int height)
        {
            if (sideDecoration.SpawnRange.x == 0f && sideDecoration.SpawnRange.y == 0f)
            {
                return elevation - height;
            }

            if (sideDecoration.SpawnRange.x == 100f && sideDecoration.SpawnRange.y == 100f)
            {
                return elevation;
            }

            var randomElevation = Random.Range(sideDecoration.SpawnRange.x, sideDecoration.SpawnRange.y) / 100 * height;
            randomElevation = Mathf.Clamp(randomElevation, sideDecoration.Height, height);

            return elevation - height + randomElevation;
        }

        private void SpawnSideDecoration(LargeHexTile largeHexTile, HexTileTemplate.SideDecoration sideDecoration, Vector3 position, Quaternion rotation)
        {
            var scale = sideDecoration.Prefab.transform.localScale;

            if (sideDecoration.XOffsetRange != Vector2.zero)
            {
                position += rotation * Vector3.right * Random.Range(sideDecoration.XOffsetRange.x, sideDecoration.XOffsetRange.y);
            }

            if (sideDecoration.ScaleAxis != 0 && sideDecoration.ScaleRange != Vector2.one)
            {
                var randomScale = Random.Range(sideDecoration.ScaleRange.x, sideDecoration.ScaleRange.y);
                scale.x = sideDecoration.ScaleAxis.HasFlag(HexTileTemplate.ScaleAxis.X) ? randomScale : scale.x;
                scale.y = sideDecoration.ScaleAxis.HasFlag(HexTileTemplate.ScaleAxis.Y) ? randomScale : scale.y;
            }

            SpawnColumnOrSideDecoration(largeHexTile, sideDecoration.Prefab, position, rotation, scale, DecorationMatrixArrayCapacity);
        }

        private void SpawnWaterfalls(LargeHexTile centerTile, float centerTileWaterLevel)
        {
            List<VfxInstance> waterfalls = null;

            foreach (var hexDir in HexDirectionExtensions.Flat)
            {
                var neighbor = centerTile.Neighbor(hexDir);
                if (!TryGetElevationAndWaterLevel(neighbor, out var neighborElevation, out var neighborWaterLevel))
                {
                    continue;
                }

                if (neighborElevation >= neighborWaterLevel)
                {
                    continue;
                }

                if (centerTileWaterLevel - neighborWaterLevel < WaterfallThreshold)
                {
                    continue;
                }

                waterfalls ??= new();

                var waterfall = WaterfallSpawner.SpawnWaterfall(centerTile, neighbor);
                waterfalls.Add(waterfall);
            }

            if (waterfalls != null)
            {
                _waterfallsByLargeHexTile.Add(centerTile, waterfalls);
            }
        }

        private void SpawnFallbackHexTile(LargeHexTile largeHexTile, Vector3 position, int elevation, float height)
        {
            position.y = elevation;

            var instance = Object.Instantiate(_fallbackHexTilePrefab, position, Quaternion.identity, _terrainRoot);
            instance.transform.localScale = new Vector3(1f, height, 1f);

            _fallbackHexTileByLargeHexTile.Add(largeHexTile, instance);
        }

        private DynamicArray<Matrix4x4> GetOrCreateMatrixArray(GameObject prefab, int initialCapacity)
        {
            if (_matrixArrayByPrefab.TryGetValue(prefab, out var matrixList))
            {
                return matrixList;
            }

            matrixList = new DynamicArray<Matrix4x4>(initialCapacity);
            _matrixArrayByPrefab.Add(prefab, matrixList);

            return matrixList;
        }

        #endregion

        #region Protected Methods

        protected abstract void GetDirectNeighborElevations(LargeHexTile largeHexTile, int[] directNeighborElevations);

        protected abstract bool TryGetElevationAndWaterLevel(LargeHexTile largeHexTile, out int elevation, out float waterLevel);

        protected abstract ((short, short), (short, short), (short, short)) GetElevationAndWaterLevel(SmallHexTile smallHexTile);

        protected abstract bool TryGetBiome(LargeHexTile largeHexTile, out HexTerrainLayer hexTerrainLayer);

        protected abstract bool TryGetPavement(SmallHexTile smallHexTile, out PavedTileState pavedTileState);
        protected abstract bool HasFootprint(SmallHexTile smallHexTile);

        protected void BuildHexTile(LargeHexTile largeHexTile)
        {
            try
            {
                var position = largeHexTile.ToCenterPosition();
                var clampedTile = largeHexTile.ClampToRegion();

                if (!TryGetElevationAndWaterLevel(clampedTile, out var elevation, out var waterLevel))
                {
                    SpawnFallbackHexTile(largeHexTile, position, 0, 1f);
                    return;
                }

                Random.InitState(largeHexTile.GetHashCode());
                GetDirectNeighborElevations(clampedTile, _directNeighborElevations, out var lowestNeighborElevation);

                var height = Mathf.Max(1, elevation - lowestNeighborElevation + 1);

                if (!TryGetHexTileTemplate(clampedTile, elevation, height, out var hexTileTemplate))
                {
                    SpawnFallbackHexTile(largeHexTile, position, Mathf.Min(lowestNeighborElevation, elevation), height);
                    return;
                }

                var randomRotation = Quaternion.Euler(0f, 60f * Random.Range(0, 7), 0f);

                if (elevation >= waterLevel)
                {
                    SpawnTopDecorations(largeHexTile, hexTileTemplate, randomRotation, elevation);
                    SpawnSideDecorations(largeHexTile, hexTileTemplate, position, _directNeighborElevations, elevation);
                    SpawnPaving(largeHexTile);
                }
                else
                {
                    SpawnWaterfalls(largeHexTile, waterLevel);
                }

                SpawnColumns(largeHexTile, hexTileTemplate, position, randomRotation, lowestNeighborElevation, elevation);
                HexTerrainColliderManager?.AddCollider(largeHexTile, Mathf.Min(lowestNeighborElevation, elevation) - 1f, height);
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to build HexTile at {largeHexTile}: {e}");
            }
        }

        protected void DestroyHexTile(LargeHexTile largeHexTile)
        {
            if (_columnsAndSideDecorationsByLargeHexTile.TryGetValue(largeHexTile, out var columnsAndSideDecorations))
            {
                foreach (var columnOrSideDecoration in columnsAndSideDecorations)
                {
                    columnOrSideDecoration.MatrixArray.RemoveAt(columnOrSideDecoration.Index);
                }

                _columnsAndSideDecorationsByLargeHexTile.Remove(largeHexTile);
                columnsAndSideDecorations.Clear();
                _columnsAndSideDecorationsListPool.Add(columnsAndSideDecorations);
            }

            foreach (var direction in SmallHexTileDirections)
            {
                var centerTile = largeHexTile.CenterTile;
                var smallHexTile = direction.HasValue ? centerTile.Neighbor(direction.Value) : centerTile;

                if (_pavementBySmallHexTile.TryGetValue(smallHexTile, out var pavement))
                {
                    pavement.MatrixArray.RemoveAt(pavement.Index);
                    _pavementBySmallHexTile.Remove(smallHexTile);
                }

                if (!_topDecorationBySmallHexTile.TryGetValue(smallHexTile, out var topDecoration))
                {
                    continue;
                }

                topDecoration.MatrixArray.RemoveAt(topDecoration.Index);
                _topDecorationBySmallHexTile.Remove(smallHexTile);
            }

            if (_waterfallsByLargeHexTile.TryGetValue(largeHexTile, out var waterfalls))
            {
                foreach (var waterfall in waterfalls)
                {
                    Vfx.Release(waterfall);
                }

                _waterfallsByLargeHexTile.Remove(largeHexTile);
            }

            if (_fallbackHexTileByLargeHexTile.TryGetValue(largeHexTile, out var fallbackHexTile))
            {
                Object.Destroy(fallbackHexTile);
                _fallbackHexTileByLargeHexTile.Remove(largeHexTile);
            }

            HexTerrainColliderManager?.RemoveCollider(largeHexTile);
        }

        protected void SpawnTopDecoration(SmallHexTile smallHexTile)
        {
            var largeHexTile = smallHexTile.ParentLargeTile; // This assumes that the LargeHexTile in the ENE and WSW directions is returned for corner-tiles

            if (!TryGetElevationAndWaterLevel(largeHexTile, out var elevation, out var waterLevel) ||
                elevation < waterLevel)
            {
                return;
            }

            Random.InitState(largeHexTile.GetHashCode());
            GetDirectNeighborElevations(largeHexTile, _directNeighborElevations, out var lowestNeighborElevation);

            var height = Mathf.Max(1, elevation - lowestNeighborElevation + 1);

            if (!TryGetHexTileTemplate(largeHexTile, elevation, height, out var hexTileTemplate) ||
                !hexTileTemplate.TryGetWeightedRandomTopDecoration(out var topDecoration))
            {
                return;
            }

            var randomRotation = Quaternion.Euler(0f, 60f * Random.Range(0, 7), 0f);
            var direction = largeHexTile.CenterTile.DirectionOfNeighbor(smallHexTile);

            SpawnTopDecoration(largeHexTile, hexTileTemplate, randomRotation, elevation, topDecoration, direction);
        }

        protected void DestroyTopDecoration(SmallHexTile smallHexTile)
        {
            if (!_topDecorationBySmallHexTile.Remove(smallHexTile, out var topDecoration))
            {
                return;
            }

            topDecoration.MatrixArray.RemoveAt(topDecoration.Index);
        }

        protected void SpawnPavement(SmallHexTile smallHexTile, PavedTileState pavedTileState)
        {
            if (!PavingTileDesc.TryGet(pavedTileState.TileTypeId, out var pavedTileDesc))
            {
                return;
            }

            AddressableAssetsManager.LoadPrefab(pavedTileDesc.PrefabAddress, prefab =>
            {
                if (!_renderer.IsValidPrototype(prefab))
                {
                    Debug.LogError($"Paving prefab {pavedTileDesc.PrefabAddress} cannot be instanced");
                    return;
                }

                var matrix = Matrix4x4.TRS(TerrainChunks.Position(smallHexTile), Quaternion.identity, Vector3.one);
                var matrixArray = GetOrCreateMatrixArray(prefab, PavementMatrixArrayCapacity);
                var index = matrixArray.Add(matrix);
                var hexTileObject = new HexTileObject(matrixArray, index);

                _pavementBySmallHexTile[smallHexTile] = hexTileObject;
                ScheduleGPUInstancerUpdate();
            });
        }

        protected void DestroyPavement(SmallHexTile smallHexTile)
        {
            if (!_pavementBySmallHexTile.Remove(smallHexTile, out var pavement))
            {
                return;
            }

            pavement.MatrixArray.RemoveAt(pavement.Index);
        }

        public bool HasPendingGPUInstancerUpdate => _isDirty;

        public void ScheduleGPUInstancerUpdate()
        {
            _isDirty = true;
        }

        protected void UpdateGPUInstancer()
        {
            if (!_isDirty)
            {
                return;
            }

            // Bound the number of upload calls when changes are scattered across the buffer.
            Span<(int Start, int Count)> changedRanges = stackalloc (int, int)[MaxMatrixUploadRanges];
            foreach (var (prefab, matrixArray) in _matrixArrayByPrefab)
            {
                if (matrixArray.HasResized)
                {
                    _renderer.Initialize(prefab, matrixArray.Items);
                    if (_snowGrassMaterialsActive && _topDecorationPrototypes.ContainsValue(prefab))
                    {
                        _renderer.ReplaceMaterials(prefab, GetSnowGrassVariant);
                    }

                    matrixArray.ResetChangeFlags();
                    continue;
                }

                if (!matrixArray.HasChanged)
                {
                    continue;
                }

                if (matrixArray.TryGetChangedRanges(changedRanges, out var rangeCount))
                {
                    for (var i = 0; i < rangeCount; i++)
                    {
                        var (start, count) = changedRanges[i];
                        _renderer.UpdateMatrices(prefab, matrixArray.Items, start, count);
                    }
                }
                else
                {
                    _renderer.UpdateMatrices(prefab, matrixArray.Items);
                }

                matrixArray.ResetChangeFlags();
            }

            _isDirty = false;
        }

        /// <summary>
        /// Draws terrain grass with snow-masked material variants while winter snow is visible, and with the original
        /// materials otherwise. Only top-decoration prototypes are changed, so tree canopies sharing a material are not.
        /// </summary>
        public void SetSnowGrassMaterialsActive(bool active)
        {
            if (_snowGrassMaterialsActive == active)
            {
                return;
            }

            _snowGrassMaterialsActive = active;
            if (!active)
            {
                ReleaseSnowGrassMaterials();
                return;
            }

            foreach (var prototype in _topDecorationPrototypes.Values)
            {
                _renderer.ReplaceMaterials(prototype, GetSnowGrassVariant);
            }
        }

        private Material GetSnowGrassVariant(Material original)
        {
            if (original == null || _snowGrassOriginals.ContainsKey(original) || !original.HasProperty("_BitCraftGroundGrass"))
            {
                return original;
            }

            if (!_snowGrassVariants.TryGetValue(original, out var variant))
            {
                variant = new Material(original) { name = original.name + " (terrain snow mask)", hideFlags = HideFlags.DontSave };
                variant.SetFloat("_BitCraftGroundGrass", 1);
                variant.SetFloat("_BitCraftSnowGrassStencil", 64);
                _snowGrassVariants.Add(original, variant);
                _snowGrassOriginals.Add(variant, original);
            }

            return variant;
        }

        private void ReleaseSnowGrassMaterials()
        {
            if (_snowGrassVariants.Count == 0)
            {
                return;
            }

            foreach (var prototype in _topDecorationPrototypes.Values)
            {
                _renderer.ReplaceMaterials(prototype, m => m != null && _snowGrassOriginals.TryGetValue(m, out var original) ? original : m);
            }

            foreach (var variant in _snowGrassVariants.Values)
            {
                Object.Destroy(variant);
            }

            _snowGrassVariants.Clear();
            _snowGrassOriginals.Clear();
        }

        protected void DestroyAllHexTiles()
        {
            ReleaseSnowGrassMaterials();
            foreach (var kvp in _matrixArrayByPrefab)
            {
                kvp.Value.Clear();
            }

            foreach (var kvp in _fallbackHexTileByLargeHexTile)
            {
                Object.DestroyImmediate(kvp.Value);
            }

            foreach (var l in _columnsAndSideDecorationsByLargeHexTile)
            {
                l.Value.Clear();
                _columnsAndSideDecorationsListPool.Add(l.Value);
            }

            _columnsAndSideDecorationsByLargeHexTile.Clear();
            _topDecorationBySmallHexTile.Clear();
            _pavementBySmallHexTile.Clear();
            _fallbackHexTileByLargeHexTile.Clear();
            _waterfallsByLargeHexTile.Clear();
            HexTerrainColliderManager?.ClearColliders();
        }

        protected void SetTopDecorationDensity(int topDecorationDensity)
        {
            foreach (var (source, prototype) in _topDecorationPrototypes)
            {
                _matrixArrayByPrefab.Remove(prototype);
                if (Application.isPlaying)
                {
                    _renderer.RemovePrototype(prototype);
                }

                if (prototype != source)
                {
                    DestroyTopDecorationClone(prototype);
                }
            }

            _topDecorationPrototypes.Clear();
            _topDecorationBySmallHexTile.Clear();
            _topDecorationDensity = topDecorationDensity;
        }

        private static void DestroyTopDecorationClone(Object clone)
        {
            if (Application.isPlaying)
            {
                Object.Destroy(clone);
            }
            else
            {
                Object.DestroyImmediate(clone);
            }
        }

        protected void AddFloatingOriginOffsetAndUpdateGPUInstancer(Vector3 offset)
        {
            foreach (var matrixArray in _matrixArrayByPrefab.Values)
            {
                if (matrixArray.Count > 0)
                {
                    matrixArray.MarkAllChanged();
                }
            }

            foreach (var columnsAndSideDecorations in _columnsAndSideDecorationsByLargeHexTile.Values)
            {
                foreach (var hexTileObject in columnsAndSideDecorations)
                {
                    MoveHexTileObject(hexTileObject);
                }
            }

            foreach (var hexTileObject in _topDecorationBySmallHexTile.Values)
            {
                MoveHexTileObject(hexTileObject);
            }

            foreach (var pavement in _pavementBySmallHexTile.Values)
            {
                MoveHexTileObject(pavement);
            }

            ScheduleGPUInstancerUpdate();
            return;

            void MoveHexTileObject(HexTileObject hexTileObject)
            {
                var matrixArray = hexTileObject.MatrixArray;
                var index = hexTileObject.Index;

                var updatedMatrix = matrixArray.Items[index];
                updatedMatrix.m03 += offset.x;
                updatedMatrix.m23 += offset.z;

                hexTileObject.MatrixArray.SetAt(index, updatedMatrix);
            }
        }

        #endregion

        #region Inner Classes

        private struct HexTileObject
        {
            public readonly DynamicArray<Matrix4x4> MatrixArray;
            public readonly int Index;

            public HexTileObject(DynamicArray<Matrix4x4> matrixArray, int index)
            {
                MatrixArray = matrixArray;
                Index = index;
            }
        }

        #endregion
    }

#if UNITY_EDITOR

    public class EditModeHexTileTerrainBuilder : HexTileTerrainBuilder
    {
        private readonly HexTerrainData _hexTerrainData;
        private readonly Transform _terrainRoot;

    #region Constructor

        public EditModeHexTileTerrainBuilder(TerrainInstanceRenderer renderer, Transform terrainRoot, GameObject fallbackHexTilePrefab, HexTerrainData hexTerrainData)
            : base(renderer, terrainRoot, fallbackHexTilePrefab)
        {
            _terrainRoot = terrainRoot;
            _hexTerrainData = hexTerrainData;
        }

    #endregion

    #region Protected Methods

        protected override void GetDirectNeighborElevations(LargeHexTile largeHexTile, int[] directNeighborElevations)
        {
            for (var i = 0; i < HexDirectionExtensions.Flat.Length; i++)
            {
                var neighbor = largeHexTile.Neighbor(HexDirectionExtensions.Flat[i]);
                directNeighborElevations[i] = _hexTerrainData.GetElevation(neighbor.Coordinates);
            }
        }

        protected override bool TryGetElevationAndWaterLevel(LargeHexTile largeHexTile, out int elevation, out float waterLevel)
        {
            elevation = _hexTerrainData.GetElevation(largeHexTile.Coordinates);
            waterLevel = _hexTerrainData.GetWaterLevel(largeHexTile.Coordinates);

            return true;
        }

        protected override ((short, short), (short, short), (short, short)) GetElevationAndWaterLevel(SmallHexTile smallHexTile)
        {
            var terrainCoordinates = smallHexTile.TerrainCoordinates();
            TryGetElevationAndWaterLevel(terrainCoordinates.Item1, out var elevation1, out var waterLevel1);
            TryGetElevationAndWaterLevel(terrainCoordinates.Item2, out var elevation2, out var waterLevel2);
            TryGetElevationAndWaterLevel(terrainCoordinates.Item3, out var elevation3, out var waterLevel3);

            return (((short)elevation1, (short)waterLevel1), ((short)elevation2, (short)waterLevel2), ((short)elevation3, (short)waterLevel3));
        }

        protected override bool TryGetBiome(LargeHexTile largeHexTile, out HexTerrainLayer hexTerrainLayer)
        {
            var biomeIndex = _hexTerrainData.GetLayerIndex(largeHexTile.Coordinates);
            if (biomeIndex == -1)
            {
                hexTerrainLayer = null;
                return false;
            }

            if (_hexTerrainData.LayersData == null || _hexTerrainData.LayersData.Length - 1 < biomeIndex)
            {
                hexTerrainLayer = null;
                return false;
            }

            hexTerrainLayer = _hexTerrainData.LayersData[biomeIndex];
            return true;
        }

        protected override bool TryGetPavement(SmallHexTile smallHexTile, out PavedTileState pavedTileState)
        {
            pavedTileState = null;
            return false;
        }

        protected override bool HasFootprint(SmallHexTile smallHexTile) => false;

    #endregion

    #region Public Methods

        public void Build(int radius)
        {
            var center = LargeHexTile.FromPosition(_terrainRoot.parent.position, 0);
            _terrainRoot.position = Vector3.zero;

            foreach (var largeHexTile in center.CoordinatesInRadius(radius))
            {
                BuildHexTile(largeHexTile);
            }

            UpdateGPUInstancer();
            Renderer.StartEditorSimulation();
        }

        public void Destroy()
        {
            DestroyAllHexTiles();

            Renderer.StopEditorSimulation();
        }

    #endregion
    }

#endif

    public class PlayModeHexTileTerrainBuilder : HexTileTerrainBuilder
    {
        private bool _snowHidesGrass;
        private readonly HexTerrainData _hexTerrainData;
        private int _radius;
        private LargeHexTile _origin;

        #region Constructor

        public PlayModeHexTileTerrainBuilder(TerrainInstanceRenderer renderer, Transform terrainRoot, GameObject fallbackHexTilePrefab, HexTerrainData hexTerrainData, LargeHexTile origin, int radius)
            : base(renderer, terrainRoot, fallbackHexTilePrefab)
        {
            _hexTerrainData = hexTerrainData;
            _origin = origin;
            _radius = radius;

            HexTerrainColliderManager = new HexTerrainColliderManager(1 + 3 * radius * (radius + 1), terrainRoot);

            _snowHidesGrass = GlobalSnowController.HidesGrass;
            SetTopDecorationDensity(_snowHidesGrass ? 0 : (int)UserPrefs.GrassDensity);
            if (_origin.Dimension == Dimensions.OVERWORLD)
            {
                SpawnHexTilesInRadius(_origin, _radius);
            }

            SpacetimeService.OnConnect += SpacetimeService_OnConnect;
            TerrainChunkState.ElevationChanged += TerrainChunk_ElevationChanged;
            UserPrefs.GrassDensity.ValueChanged += GrassDensity_OnValueChanged;
            SpacetimeService_OnConnect(SpacetimeService.conn, default, null);
        }

        public void ReleaseTopDecorations()
        {
            UserPrefs.GrassDensity.ValueChanged -= GrassDensity_OnValueChanged;
            SetSnowGrassMaterialsActive(false);
            SetTopDecorationDensity(0);
        }

        #endregion

        #region Private Methods

        private void SpacetimeService_OnConnect(DbConnection dbConnection, Identity identity, string authToken)
        {
            PillarShapingState.OnLocationChanged += PillarShapingState_OnLocationChanged;
            dbConnection.Db.LocationState.OnUpdate += LocationState_OnUpdate;
            dbConnection.Db.BuildingState.OnInsert += BuildingState_OnInsert;
            dbConnection.Db.ResourceState.OnInsert += ResourceState_OnInsert;
            dbConnection.Db.PavedTileState.OnInsert += PavedTileState_OnInsert;
            dbConnection.Db.PavedTileState.OnBeforeDelete += PavedTileState_OnBeforeDelete;
            dbConnection.Db.ProjectSiteState.OnInsert += ProjectSiteState_OnInsert;
            dbConnection.Db.DroppedInventoryState.OnInsert += DroppedInventoryState_OnInsert;
        }

        private void TerrainChunk_ElevationChanged(TerrainChunkState oldValue, TerrainChunkState newValue, EventContext dbEvent, LargeHexTile changedLargeHexTile)
        {
            foreach (var largeHexTileToUpdate in changedLargeHexTile.CoordinatesInRadius(1))
            {
                DestroyHexTile(largeHexTileToUpdate);
                BuildHexTile(largeHexTileToUpdate);
            }

            ScheduleGPUInstancerUpdate();
        }

        private void PillarShapingState_OnLocationChanged(LargeHexTile largeTile)
        {
            if (_origin.DistanceTo(largeTile) <= _radius)
            {
                DestroyHexTile(largeTile);
                BuildHexTile(largeTile);
                ScheduleGPUInstancerUpdate();
            }
        }

        private void BuildingState_OnInsert(EventContext context, BuildingState row)
        {
            var loc = context.Db.LocationState.EntityId.Find(row.EntityId);
            if (loc != null) // Some buildings such as sentinel dungeon are known outside location subscription range
            {
                DestroyTopDecorations(loc, row);
            }
        }

        private void ProjectSiteState_OnInsert(EventContext context, ProjectSiteState row)
        {
            SharedGameObject.Instance.StartCoroutine(DestroyTopDecorations(row));
        }

        private void DroppedInventoryState_OnInsert(EventContext context, DroppedInventoryState row)
        {
            var locationState = context.Db.LocationState.EntityId.Find(row.EntityId);
            if (locationState == null)
            {
                return;
            }

            DestroyTopDecoration(locationState.SmallHexTileCoordinates);
            ScheduleGPUInstancerUpdate();
        }

        private void PavedTileState_OnInsert(EventContext context, PavedTileState row)
        {
            var locationState = context.Db.LocationState.EntityId.Find(row.EntityId);
            if (locationState == null || _origin.DistanceTo(locationState.SmallHexTileCoordinates.ParentLargeTile) > _radius)
            {
                return;
            }

            DestroyTopDecoration(locationState.SmallHexTileCoordinates);
            SpawnPavement(locationState.SmallHexTileCoordinates, row);
            ScheduleGPUInstancerUpdate();
        }

        private void PavedTileState_OnBeforeDelete(EventContext context, PavedTileState row)
        {
            var locationState = context.Db.LocationState.EntityId.Find(row.EntityId);
            if (locationState == null)
            {
                return;
            }

            DestroyPavement(locationState.SmallHexTileCoordinates);
            ScheduleGPUInstancerUpdate();
        }

        private void ResourceState_OnInsert(EventContext context, ResourceState row)
        {
            var locationState = context.Db.LocationState.EntityId.Find(row.EntityId);
            if (locationState == null)
            {
                return;
            }

            DestroyTopDecoration(locationState.SmallHexTileCoordinates);
            ScheduleGPUInstancerUpdate();
        }

        private void LocationState_OnUpdate(EventContext dbEvent, LocationState oldValue, LocationState newValue)
        {
            if (BuildingState.TryGet(newValue.EntityId, out var buildingState))
            {
                DestroyTopDecorations(newValue, buildingState);
            }
        }

        private void GrassDensity_OnValueChanged(int newValue)
        {
            SetTopDecorationDensity(_snowHidesGrass ? 0 : newValue);

            foreach (var largeHexTile in _origin.CoordinatesInRadius(_radius))
            {
                SpawnTopDecorations(largeHexTile);
            }

            ScheduleGPUInstancerUpdate();
        }

        /// <summary>Hides terrain grass under full winter snow cover, restoring the saved Grass Density afterwards.</summary>
        public void SetSnowGrassHidden(bool hidden)
        {
            if (_snowHidesGrass == hidden) return;
            _snowHidesGrass = hidden;
            GrassDensity_OnValueChanged(UserPrefs.GrassDensity);
        }

        private void DestroyTopDecorations(LocationState locationState, BuildingState buildingState)
        {
            foreach (var (smallHexTile, footprintType) in buildingState.Footprint(locationState.SmallHexTileCoordinates))
            {
                if (footprintType != FootprintType.Perimeter)
                {
                    DestroyTopDecoration(smallHexTile);
                }
            }

            ScheduleGPUInstancerUpdate();
        }

        private IEnumerator DestroyTopDecorations(ProjectSiteState projectSiteState)
        {
            yield return null; //Wait for one frame, as the OngoingProjects dictionary inside ProjectSiteState might not be initialized yet -.-

            foreach (var (smallHexTile, footprintType) in projectSiteState.Footprint)
            {
                if (footprintType != FootprintType.Perimeter)
                {
                    DestroyTopDecoration(smallHexTile);
                }
            }

            ScheduleGPUInstancerUpdate();
        }

        private void SpawnHexTilesInRadius(LargeHexTile origin, int radius)
        {
            foreach (var largeHexTile in origin.CoordinatesInRadius(radius))
            {
                BuildHexTile(largeHexTile);
            }

            ScheduleGPUInstancerUpdate();
        }

        #endregion

        #region Protected Methods

        protected override void GetDirectNeighborElevations(LargeHexTile largeHexTile, int[] directNeighborElevations)
        {
            var l0 = largeHexTile.Neighbor(HexDirectionExtensions.Flat[0]);
            var l1 = largeHexTile.Neighbor(HexDirectionExtensions.Flat[1]);
            var l2 = largeHexTile.Neighbor(HexDirectionExtensions.Flat[2]);
            var l3 = largeHexTile.Neighbor(HexDirectionExtensions.Flat[3]);
            var l4 = largeHexTile.Neighbor(HexDirectionExtensions.Flat[4]);
            var l5 = largeHexTile.Neighbor(HexDirectionExtensions.Flat[5]);
            var c0 = l0.ChunkCoordinates;
            var c1 = l1.ChunkCoordinates;
            var c2 = l2.ChunkCoordinates;
            var c3 = l3.ChunkCoordinates;
            var c4 = l4.ChunkCoordinates;
            var c5 = l5.ChunkCoordinates;
            if (c0 == c1 & c1 == c2 & c2 == c3 & c3 == c4 & c4 == c5)
            {
                var chunk = TerrainChunks.GetTerrainChunk(c0);
                if (chunk != null)
                {
                    directNeighborElevations[0] = chunk.GetElevation(l0);
                    directNeighborElevations[1] = chunk.GetElevation(l1);
                    directNeighborElevations[2] = chunk.GetElevation(l2);
                    directNeighborElevations[3] = chunk.GetElevation(l3);
                    directNeighborElevations[4] = chunk.GetElevation(l4);
                    directNeighborElevations[5] = chunk.GetElevation(l5);
                }
                else
                {
                    directNeighborElevations[0] = directNeighborElevations[1] = directNeighborElevations[2] =
                        directNeighborElevations[3] = directNeighborElevations[4] = directNeighborElevations[5] = 0;
                }
            }
            else
            {
                directNeighborElevations[0] = TerrainChunks.GetElevation(l0);
                directNeighborElevations[1] = TerrainChunks.GetElevation(l1);
                directNeighborElevations[2] = TerrainChunks.GetElevation(l2);
                directNeighborElevations[3] = TerrainChunks.GetElevation(l3);
                directNeighborElevations[4] = TerrainChunks.GetElevation(l4);
                directNeighborElevations[5] = TerrainChunks.GetElevation(l5);
            }

            if (FloatingPlatforms.HasAny)
            {
                //Draw the seabed under floating platforms
                directNeighborElevations[0] = FloatingPlatforms.RenderElevation(l0, directNeighborElevations[0]);
                directNeighborElevations[1] = FloatingPlatforms.RenderElevation(l1, directNeighborElevations[1]);
                directNeighborElevations[2] = FloatingPlatforms.RenderElevation(l2, directNeighborElevations[2]);
                directNeighborElevations[3] = FloatingPlatforms.RenderElevation(l3, directNeighborElevations[3]);
                directNeighborElevations[4] = FloatingPlatforms.RenderElevation(l4, directNeighborElevations[4]);
                directNeighborElevations[5] = FloatingPlatforms.RenderElevation(l5, directNeighborElevations[5]);
            }
        }

        protected override bool TryGetElevationAndWaterLevel(LargeHexTile largeHexTile, out int elevation, out float waterLevel)
        {
            var found = TerrainChunks.ElevationAndWaterLevel(largeHexTile, out elevation, out waterLevel);
            elevation = FloatingPlatforms.RenderElevation(largeHexTile, elevation); //Draw the seabed under floating platforms
            return found;
        }

        protected override ((short, short), (short, short), (short, short)) GetElevationAndWaterLevel(SmallHexTile smallHexTile)
        {
            return smallHexTile.TerrainElevationAndWaterLevel();
        }

        protected override bool TryGetBiome(LargeHexTile largeHexTile, out HexTerrainLayer hexTerrainLayer)
        {
            if (!TerrainChunks.TryGetBiome(largeHexTile, out var biome))
            {
                hexTerrainLayer = null;
                return false;
            }

            var biomeIndex = (int)biome;
            if (_hexTerrainData.LayersData == null || _hexTerrainData.LayersData.Length - 1 < biomeIndex)
            {
                hexTerrainLayer = null;
                return false;
            }

            hexTerrainLayer = _hexTerrainData.LayersData[biomeIndex];
            return true;
        }

        protected override bool TryGetPavement(SmallHexTile smallHexTile, out PavedTileState footprintTileState)
        {
            if (PavedTileState.TryGetComponentAtLocation(smallHexTile, out var result))
            {
                footprintTileState = result;
                return true;
            }

            footprintTileState = null;
            return false;
        }

        protected override bool HasFootprint(SmallHexTile smallHexTile) => FootprintTileState.TryGetFootprintsOnLocation(smallHexTile, out var footprints) &&
                                                                           footprints.Any(a => a.FootprintType != FootprintType.Perimeter);

        #endregion

        #region Public Methods

        public void ChangeOrigin(LargeHexTile newOrigin)
        {
            if (newOrigin == _origin)
            {
                return;
            }

            if (_origin.Dimension == Dimensions.OVERWORLD && newOrigin.Dimension != Dimensions.OVERWORLD)
            {
                DestroyAllHexTiles();
                ScheduleGPUInstancerUpdate();

                _origin = default;
                return;
            }

            if (_origin.Dimension != Dimensions.OVERWORLD && newOrigin.Dimension == Dimensions.OVERWORLD)
            {
                SpawnHexTilesInRadius(newOrigin, _radius);
                ScheduleGPUInstancerUpdate();

                _origin = newOrigin;
                return;
            }

            if (newOrigin.Dimension != Dimensions.OVERWORLD)
            {
                return;
            }

            foreach (var removedTile in LargeHexTile.CoordinatesInRadiusSubtract(_origin, _radius, newOrigin, _radius))
            {
                DestroyHexTile(removedTile);
            }

            foreach (var addedTile in LargeHexTile.CoordinatesInRadiusSubtract(newOrigin, _radius, _origin, _radius))
            {
                BuildHexTile(addedTile);
            }

            ScheduleGPUInstancerUpdate();
            _origin = newOrigin;
        }

        public void ChangeRadius(int radius)
        {
            if (_radius == radius)
            {
                return;
            }

            if (radius > _radius)
            {
                foreach (var addedLargeHexTile in LargeHexTile.CoordinatesInRadiusSubtract(_origin, radius, _origin, _radius))
                {
                    BuildHexTile(addedLargeHexTile);
                }
            }
            else
            {
                foreach (var removedLargeHexTile in LargeHexTile.CoordinatesInRadiusSubtract(_origin, _radius, _origin, radius))
                {
                    DestroyHexTile(removedLargeHexTile);
                }
            }

            ScheduleGPUInstancerUpdate();

            _radius = radius;
        }

        public void RefreshLargeHexTile(LargeHexTile largeHexTile)
        {
            DestroyHexTile(largeHexTile);
            BuildHexTile(largeHexTile);
            ScheduleGPUInstancerUpdate();
        }

        public void SpawnTopDecorations(LargeHexTile largeHexTile)
        {
            foreach (var smallHexTile in SmallHexTile.CoordinatesInRadius(largeHexTile.CenterTile, 1))
            {
                SpawnTopDecoration(smallHexTile);
            }

            ScheduleGPUInstancerUpdate();
        }

        public void DestroyTopDecorations(LargeHexTile largeHexTile)
        {
            foreach (var smallHexTile in SmallHexTile.CoordinatesInRadius(largeHexTile.CenterTile, 1))
            {
                DestroyTopDecoration(smallHexTile);
            }

            ScheduleGPUInstancerUpdate();
        }

        public void AddFloatingOriginOffset(Vector3 offset)
        {
            HexTerrainColliderManager.AddFloatingOriginOffset(offset);
            AddFloatingOriginOffsetAndUpdateGPUInstancer(offset);
        }

        public void LateUpdate()
        {
            UpdateGPUInstancer();
        }

        #endregion
    }
}