using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BitCraft.GameSystems.AssetManagement;
using BitCraft.Spacetime;
using UnityEngine;

namespace BitCraft
{
    public static class WallRenderer
    {
        private static bool _isInitialized;
        private static Transform _objectPoolTransform;
        private static bool _isDeferredUpdateScheduled;
        private static readonly MultiPrefabPool MainPrefabPool = new();
        private static readonly MultiPrefabPool PseudoEntityPrefabPool = new(newObjectCallback: OnPseudoEntityPrefabInstanceCreated);
        private static readonly Dictionary<string, GameObject> PrefabByAssetGuid = new();
        private static readonly Dictionary<SmallHexTile, IDynamicModel> DynamicModelByLocation = new();
        private static readonly Dictionary<SmallHexTile, IDynamicModel> PseudoEntityDynamicModelByLocation = new();
        private static readonly HashSet<SmallHexTile> MovingPseudoEntityLocations = new();
        private static readonly WaitForEndOfFrame WaitForEndOfFrame = new();
        private static readonly Dictionary<ulong, (BuildingState oldValue, BuildingState newValue)> UpdatedBuildingStates = new();
        private static readonly Dictionary<ulong, (LocationState oldValue, LocationState newValue)> UpdatedLocationStates = new();

        #region Private Methods

        [RuntimeInitializeOnLoadMethod]
        private static void RuntimeInitializeOnLoad()
        {
            GameInitializer.OnSubscriptionsLoaded += Init;
        }

        private static void Init()
        {
            SpacetimeService.conn.Db.BuildingState.OnUpdate += BuildingState_OnUpdate;
            SpacetimeService.conn.Db.LocationState.OnUpdate += LocationState_OnUpdate;

            if (_isInitialized)
            {
                return;
            }

            _isInitialized = true;
            _objectPoolTransform = new GameObject($"{nameof(WallRenderer)} ObjectPool").transform;

            foreach (var wallDesc in SpacetimeService.conn.Db.WallDesc.Iter())
            {
                InitPrefab(wallDesc.LargePostAssetName);
                InitPrefab(wallDesc.SmallPostAssetName);

                foreach (var wallAssetName in wallDesc.WallAssetNames)
                {
                    InitPrefab(wallAssetName);
                }
            }

            foreach (var gateDesc in SpacetimeService.conn.Db.GateDesc.Iter())
            {
                InitPrefab(gateDesc.SmallPostAssetName);
            }

            VisibleEntityManager.OnBuildingSpawned += VisibleEntityManagerOnBuildingSpawned;
            VisibleEntityManager.OnBuildingDespawning += VisibleEntityManager_OnBuildingDespawning;
            PlaceProjectSiteController.Instance.OnPlanningStarted += PlaceProjectSiteController_OnPlanningStarted;
            PlaceProjectSiteController.Instance.OnBuildPositionChanging += PlaceProjectSiteController_OnBuildPositionChanging;
            PlaceProjectSiteController.Instance.OnBuildPositionChanged += PlaceProjectSiteController_OnBuildPositionChanged;
            PlaceProjectSiteController.Instance.OnPlanningEnding += PlaceProjectSiteController_OnPlanningEnding;
        }

        private static void InitPrefab(string guid)
        {
            AddressableAssetsManager.LoadFromGuid<GameObject>(guid, prefab =>
            {
                if (prefab != null)
                {
                    PrefabByAssetGuid.TryAdd(guid, prefab);
                }
            });
        }

        private static void OnPseudoEntityPrefabInstanceCreated(GameObject prefabInstance)
        {
            foreach (var renderer in prefabInstance.GetComponentsInChildren<Renderer>())
            {
                if (renderer.sharedMaterials.Length == 1)
                {
                    renderer.sharedMaterial = PlaceProjectSiteController.Instance.StaticBlueprintMat;
                    continue;
                }

                renderer.SetSharedMaterials(Enumerable.Repeat(PlaceProjectSiteController.Instance.StaticBlueprintMat, renderer.sharedMaterials.Length).ToList());
            }
        }

        private static void VisibleEntityManagerOnBuildingSpawned(BuildingState buildingState)
        {
            if (buildingState == null ||
                !TryGetBuildingDesc(buildingState.BuildingDescriptionId, out var buildingDesc) ||
                !IsDynamicModel(buildingDesc) ||
                !TryGetLocation(buildingState.EntityId, out var location))
            {
                return;
            }

            CreateDynamicModels(buildingState, buildingDesc, location, false);
        }

        private static void BuildingState_OnUpdate(EventContext dbEvent, BuildingState oldValue, BuildingState newValue)
        {
            if (oldValue.DirectionIndex == newValue.DirectionIndex ||
                !TryGetBuildingDesc(newValue.BuildingDescriptionId, out var buildingDesc) ||
                !IsDynamicModel(buildingDesc) ||
                SharedGameObject.Instance == null)
            {
                return;
            }

            UpdatedBuildingStates.Add(newValue.EntityId, new ValueTuple<BuildingState, BuildingState>(oldValue, newValue));
            if (!_isDeferredUpdateScheduled)
            {
                SharedGameObject.Instance.StartCoroutine(UpdateDynamicModelsAtEndOfFrame());
            }
        }

        private static void VisibleEntityManager_OnBuildingDespawning(BuildingState buildingState)
        {
            if (buildingState == null ||
                !TryGetBuildingDesc(buildingState.BuildingDescriptionId, out var buildingDesc) ||
                !IsDynamicModel(buildingDesc) ||
                !TryGetLocation(buildingState.EntityId, out var location))
            {
                return;
            }

            DestroyDynamicModels(buildingState, location, false);
        }

        private static void LocationState_OnUpdate(EventContext dbEvent, LocationState oldValue, LocationState newValue)
        {
            if (!BuildingState.TryGet(newValue.EntityId, out var buildingState) ||
                !TryGetBuildingDesc(buildingState.BuildingDescriptionId, out var buildingDesc) ||
                !IsDynamicModel(buildingDesc) ||
                SharedGameObject.Instance == null)
            {
                return;
            }

            UpdatedLocationStates.Add(newValue.EntityId, new ValueTuple<LocationState, LocationState>(oldValue, newValue));
            if (!_isDeferredUpdateScheduled)
            {
                SharedGameObject.Instance.StartCoroutine(UpdateDynamicModelsAtEndOfFrame());
            }
        }

        private static void PlaceProjectSiteController_OnPlanningStarted()
        {
            var buildingState = PlaceProjectSiteController.CurrentPseudoEntity.BuildingState;
            var location = PlaceProjectSiteController.CurrentPseudoEntity.Location;

            if (buildingState == null ||
                !TryGetBuildingDesc(buildingState.BuildingDescriptionId, out var buildingDesc) ||
                !IsDynamicModel(buildingDesc))
            {
                return;
            }

            if (PlaceProjectSiteController.CurrentPseudoEntity.MovedEntityId != 0 &&
                TryGetBuildingState(PlaceProjectSiteController.CurrentPseudoEntity.MovedEntityId, out var originalBuildingState))
            {
                foreach (var footprintTile in GetFootprint(originalBuildingState, location))
                {
                    MovingPseudoEntityLocations.Add(footprintTile);
                }

                DestroyDynamicModels(originalBuildingState, location, false);
                CreateDynamicModels(originalBuildingState, buildingDesc, location, false);
            }

            CreateDynamicModels(buildingState, buildingDesc, location, true);
        }

        private static void PlaceProjectSiteController_OnBuildPositionChanging()
        {
            var buildingState = PlaceProjectSiteController.CurrentPseudoEntity.BuildingState;
            var location = PlaceProjectSiteController.CurrentPseudoEntity.Location;

            if (buildingState == null ||
                !TryGetBuildingDesc(buildingState.BuildingDescriptionId, out var buildingDesc) ||
                !IsDynamicModel(buildingDesc))
            {
                return;
            }

            DestroyDynamicModels(buildingState, location, true);
        }

        private static void PlaceProjectSiteController_OnBuildPositionChanged()
        {
            var buildingState = PlaceProjectSiteController.CurrentPseudoEntity.BuildingState;
            var location = PlaceProjectSiteController.CurrentPseudoEntity.Location;

            if (buildingState == null ||
                !TryGetBuildingDesc(buildingState.BuildingDescriptionId, out var buildingDesc) ||
                !IsDynamicModel(buildingDesc))
            {
                return;
            }

            CreateDynamicModels(buildingState, buildingDesc, location, true);
        }

        private static void PlaceProjectSiteController_OnPlanningEnding(bool hasBeenBuilt)
        {
            var buildingState = PlaceProjectSiteController.CurrentPseudoEntity.BuildingState;
            var location = PlaceProjectSiteController.CurrentPseudoEntity.Location;

            if (buildingState == null ||
                !TryGetBuildingDesc(buildingState.BuildingDescriptionId, out var buildingDesc) ||
                !IsDynamicModel(buildingDesc))
            {
                return;
            }

            MovingPseudoEntityLocations.Clear();

            if (PlaceProjectSiteController.CurrentPseudoEntity.MovedEntityId != 0 &&
                TryGetBuildingState(PlaceProjectSiteController.CurrentPseudoEntity.MovedEntityId, out var originalBuildingState) &&
                TryGetLocation(PlaceProjectSiteController.CurrentPseudoEntity.MovedEntityId, out var originalLocation) &&
                (!hasBeenBuilt || location == originalLocation))
            {
                DestroyDynamicModels(originalBuildingState, originalLocation, false);
                CreateDynamicModels(originalBuildingState, buildingDesc, originalLocation, false);
            }

            DestroyDynamicModels(buildingState, location, true);
        }

        private static IEnumerator UpdateDynamicModelsAtEndOfFrame()
        {
            _isDeferredUpdateScheduled = true;

            yield return WaitForEndOfFrame;

            foreach (var (entityId, updatedBuildingState) in UpdatedBuildingStates)
            {
                if (UpdatedLocationStates.TryGetValue(entityId, out var updatedLocationState))
                {
                    DestroyDynamicModels(updatedBuildingState.oldValue, updatedLocationState.oldValue.SmallHexTileCoordinates, false);
                    CreateDynamicModels(updatedBuildingState.newValue, updatedLocationState.newValue.SmallHexTileCoordinates, false);
                    UpdatedLocationStates.Remove(entityId);
                }
                else if (TryGetLocation(entityId, out var location))
                {
                    DestroyDynamicModels(updatedBuildingState.oldValue, location, false);
                    CreateDynamicModels(updatedBuildingState.newValue, location, false);
                }
            }

            foreach (var (entityId, updatedLocationState) in UpdatedLocationStates)
            {
                if (UpdatedBuildingStates.TryGetValue(entityId, out var updatedBuildingState))
                {
                    DestroyDynamicModels(updatedBuildingState.oldValue, updatedLocationState.oldValue.SmallHexTileCoordinates, false);
                    CreateDynamicModels(updatedBuildingState.newValue, updatedLocationState.newValue.SmallHexTileCoordinates, false);
                }
                else if (TryGetBuildingState(entityId, out var buildingState))
                {
                    DestroyDynamicModels(buildingState, updatedLocationState.oldValue.SmallHexTileCoordinates, false);
                    CreateDynamicModels(buildingState, updatedLocationState.newValue.SmallHexTileCoordinates, false);
                }
            }

            UpdatedBuildingStates.Clear();
            UpdatedLocationStates.Clear();
            _isDeferredUpdateScheduled = false;
        }

        private static void CreateDynamicModels(BuildingState buildingState, SmallHexTile location, bool isPseudoEntity)
        {
            if (TryGetBuildingDesc(buildingState.BuildingDescriptionId, out var buildingDesc))
            {
                CreateDynamicModels(buildingState, buildingDesc, location, isPseudoEntity);
            }
        }

        private static void CreateDynamicModels(BuildingState buildingState, BuildingDesc buildingDesc, SmallHexTile location, bool isPseudoEntity)
        {
            var dictionary = isPseudoEntity ? PseudoEntityDynamicModelByLocation : DynamicModelByLocation;

            foreach (var footprintTile in GetFootprint(buildingState, location))
            {
                if (!TryCreateDynamicModel(buildingState, buildingDesc, footprintTile, isPseudoEntity, out var dynamicModel))
                {
                    continue;
                }

                dictionary[footprintTile] = dynamicModel;
                UpdateDynamicModel(footprintTile, isPseudoEntity, dynamicModel);
                UpdateSurroundingDynamicModels(footprintTile);
            }
        }

        private static bool TryCreateDynamicModel(BuildingState buildingState, BuildingDesc buildingDesc, SmallHexTile location, bool isPseudoEntity, out IDynamicModel dynamicModel)
        {
            if (!TryGetParent(buildingState.EntityId, location, isPseudoEntity, out var parent))
            {
                dynamicModel = null;
                return false;
            }

            if (buildingDesc.HasCategory(BuildingCategory.Wall))
            {
                dynamicModel = CreateWall(buildingState, location, isPseudoEntity, parent);
                return true;
            }

            if (buildingDesc.HasCategory(BuildingCategory.Gate))
            {
                dynamicModel = CreateGate(buildingState, location, isPseudoEntity, parent);
                return true;
            }

            Debug.LogError($"Failed to render wall - DynamicModel case is not handled");
            dynamicModel = null;
            return false;
        }

        private static IDynamicModel CreateWall(BuildingState buildingState, SmallHexTile location, bool isPseudoEntity, Transform parent)
        {
            if (!TryGetWallDesc(buildingState.BuildingDescriptionId, out var wallDesc) ||
                !TryGetPrefab(wallDesc.LargePostAssetName, out var largePostPrefab) ||
                !TryGetPrefab(wallDesc.SmallPostAssetName, out var smallPostPrefab))
            {
                return null;
            }

            var wallPrefabs = new GameObject[wallDesc.WallAssetNames.Count];
            for (var i = 0; i < wallPrefabs.Length; i++)
            {
                if (!TryGetPrefab(wallDesc.WallAssetNames[i], out var prefab))
                {
                    return null;
                }

                wallPrefabs[i] = prefab;
            }

            return new Wall(buildingState, location, isPseudoEntity, parent, largePostPrefab, smallPostPrefab, wallPrefabs);
        }

        private static IDynamicModel CreateGate(BuildingState buildingState, SmallHexTile location, bool isPseudoEntity, Transform parent)
        {
            if (!TryGetGateDesc(buildingState.BuildingDescriptionId, out var gateDesc) ||
                !TryGetPrefab(gateDesc.SmallPostAssetName, out var smallPostPrefab))
            {
                return null;
            }

            return new Gate(location, isPseudoEntity, parent, smallPostPrefab);
        }

        private static void UpdateDynamicModel(SmallHexTile location, bool isPseudoEntity, IDynamicModel dynamicModel)
        {
            var prefabPool = isPseudoEntity ? PseudoEntityPrefabPool : MainPrefabPool;
            var surroundingDynamicModelsDirections = GetSurroundingDynamicModelInfo(location).ToArray();

            DestroyPrefabInstances(dynamicModel.PrefabInstances, prefabPool);
            dynamicModel.PrefabInstances.Clear();
            dynamicModel.UpdateModel(surroundingDynamicModelsDirections);
        }

        private static void UpdateSurroundingDynamicModels(SmallHexTile location)
        {
            foreach (var immediateNeighbor in location.ImmediateNeighbors)
            {
                if (DynamicModelByLocation.TryGetValue(immediateNeighbor, out var dynamicModel))
                {
                    UpdateDynamicModel(immediateNeighbor, false, dynamicModel);
                }
            }
        }

        private static IEnumerable<(HexDirection, bool)> GetSurroundingDynamicModelInfo(SmallHexTile location)
        {
            if (MovingPseudoEntityLocations.Contains(location) && !PseudoEntityDynamicModelByLocation.ContainsKey(location))
            {
                yield break;
            }

            foreach (var direction in HexDirectionExtensions.Flat)
            {
                var neighbor = location.Neighbor(direction);
                var isPseudoEntity = PseudoEntityDynamicModelByLocation.ContainsKey(neighbor);

                if (isPseudoEntity ||
                    !MovingPseudoEntityLocations.Contains(neighbor) &&
                    DynamicModelByLocation.ContainsKey(neighbor))
                {
                    yield return new(direction, isPseudoEntity);
                }
            }
        }

        private static bool IsDynamicModel(BuildingDesc buildingDesc) => buildingDesc.HasCategory(BuildingCategory.Wall) ||
                                                                         buildingDesc.HasCategory(BuildingCategory.Gate);

        private static IEnumerable<SmallHexTile> GetFootprint(BuildingState buildingState, SmallHexTile location)
        {
            foreach (var (footprintTile, footprintType) in buildingState.Footprint(location))
            {
                if (footprintType == FootprintType.Hitbox)
                {
                    yield return footprintTile;
                }
            }
        }

        private static bool TryGetBuildingState(ulong entityId, out BuildingState buildingState)
        {
            if (BuildingState.TryGet(entityId, out buildingState))
            {
                return true;
            }

            Debug.LogError($"Failed to render wall - BuildingState is null for EntityId: {entityId}");
            return false;
        }

        private static bool TryGetLocation(ulong entityId, out SmallHexTile location)
        {
            if (LocationState.TryGet(entityId, out var locationState))
            {
                location = locationState.SmallHexTileCoordinates;
                return true;
            }

            Debug.LogError($"Failed to render wall - LocationState is null for EntityId: {entityId}");
            location = default;
            return false;
        }

        private static bool TryGetBuildingDesc(int buildingDescriptionId, out BuildingDesc buildingDesc)
        {
            if (BuildingDesc.TryGet(buildingDescriptionId, out buildingDesc))
            {
                return true;
            }

            Debug.LogError($"Failed to render wall - BuildingDesc is null for BuildingDescriptionId: {buildingDescriptionId}");
            return false;
        }

        private static bool TryGetWallDesc(int buildingDescriptionId, out WallDesc wallDesc)
        {
            if (WallDesc.TryGet(buildingDescriptionId, out wallDesc))
            {
                return true;
            }

            Debug.LogError($"Failed to render wall - WallDesc is null for BuildingDescriptionId: {buildingDescriptionId}");
            return false;
        }

        private static bool TryGetGateDesc(int buildingDescriptionId, out GateDesc gateDesc)
        {
            if (GateDesc.TryGet(buildingDescriptionId, out gateDesc))
            {
                return true;
            }

            Debug.LogError($"Failed to render wall - GateDesc is null for BuildingDescriptionId: {buildingDescriptionId}");
            return false;
        }

        private static bool TryGetParent(ulong entityId, SmallHexTile location, bool isPseudoEntity, out Transform parent)
        {
            if (isPseudoEntity)
            {
                parent = PlaceProjectSiteController.Instance.Feature?.Model.transform;
                if (parent != null)
                {
                    return true;
                }

                Debug.LogError($"Failed to render wall - PlaceProjectSiteController model is null for PseudoEntity");
                return false;
            }

            if (MainSceneController.Shared.VisibleEntityManager.Buildings.TryGetValue(entityId, out var entity) && entity?.Model != null)
            {
                parent = entity.Model.transform;
                return true;
            }

            if (MainSceneController.Shared.EntityIsVisible(location))
            {
                Debug.LogError($"Failed to render wall - VisibleEntity is null for EntityId: {entityId}");
            }

            parent = null;
            return false;
        }

        private static bool TryGetPrefab(string assetName, out GameObject prefab)
        {
            if (PrefabByAssetGuid.TryGetValue(assetName, out prefab) && prefab != null)
            {
                return true;
            }

            Debug.LogError($"Failed to render wall - Asset is not addressable: {assetName}");
            return false;
        }

        private static void DestroyPrefabInstances(IEnumerable<GameObject> prefabInstances, MultiPrefabPool prefabPool)
        {
            foreach (var prefabInstance in prefabInstances)
            {
                prefabPool.Release(prefabInstance);
                prefabInstance.transform.SetParent(_objectPoolTransform);
            }
        }

        private static void DestroyDynamicModels(BuildingState buildingState, SmallHexTile location, bool isPseudoEntity)
        {
            var prefabPool = isPseudoEntity ? PseudoEntityPrefabPool : MainPrefabPool;
            var dictionary = isPseudoEntity ? PseudoEntityDynamicModelByLocation : DynamicModelByLocation;

            foreach (var footprintTile in GetFootprint(buildingState, location))
            {
                if (!dictionary.TryGetValue(footprintTile, out var dynamicModel))
                {
                    continue;
                }

                dictionary.Remove(footprintTile);
                DestroyPrefabInstances(dynamicModel.PrefabInstances, prefabPool);
                UpdateSurroundingDynamicModels(footprintTile);
            }
        }

        #endregion

        #region Inner classes

        private interface IDynamicModel
        {
            List<GameObject> PrefabInstances { get; }

            void UpdateModel(IEnumerable<(HexDirection, bool)> surroundingDynamicModelInfo);
        }

        private class Wall : IDynamicModel
        {
            public List<GameObject> PrefabInstances { get; }

            private readonly BuildingState _buildingState;
            private readonly SmallHexTile _location;
            private readonly bool _isPseudoEntity;
            private readonly Transform _parent;
            private readonly GameObject _largePostPrefab;
            private readonly GameObject _smallPostPrefab;
            private readonly GameObject[] _wallPrefabs;

            public Wall(BuildingState buildingState, SmallHexTile location, bool isPseudoEntity, Transform parent, GameObject largePostPrefab, GameObject smallPostPrefab, GameObject[] wallPrefabs)
            {
                PrefabInstances = new List<GameObject>();

                _buildingState = buildingState;
                _location = location;
                _isPseudoEntity = isPseudoEntity;
                _parent = parent;
                _largePostPrefab = largePostPrefab;
                _smallPostPrefab = smallPostPrefab;
                _wallPrefabs = wallPrefabs;
            }

            private void CreateLargePostPrefab()
            {
                var prefabPool = _isPseudoEntity ? PseudoEntityPrefabPool : MainPrefabPool;
                var largePostPrefabInstance = prefabPool.Get(_largePostPrefab);
                largePostPrefabInstance.transform.SetParent(_parent);
                largePostPrefabInstance.transform.localPosition = Vector3.zero;

                PrefabInstances.Add(largePostPrefabInstance);
            }

            private void CreateWallPrefab(IReadOnlyList<(HexDirection, bool)> surroundingDynamicModelInfo)
            {
                var neighborA = surroundingDynamicModelInfo[0];
                var neighborB = surroundingDynamicModelInfo[1];
                var direction = neighborA.Item1 < neighborB.Item1 ? neighborA.Item1 : neighborB.Item1;
                var axisValue = 0;

                switch (direction)
                {
                    case HexDirection.Ne:
                    case HexDirection.Sw:
                        axisValue = Mathf.Abs(_location.Coordinates.Z);
                        break;
                    case HexDirection.E:
                    case HexDirection.W:
                        axisValue = Mathf.Abs(_location.Coordinates.Y);
                        break;
                    case HexDirection.Nw:
                    case HexDirection.Se:
                        axisValue = Mathf.Abs(_location.Coordinates.X);
                        break;
                }

                var wallPrefab = _wallPrefabs[axisValue % _wallPrefabs.Length];
                var prefabPool = _isPseudoEntity || neighborA.Item2 || neighborB.Item2 ? PseudoEntityPrefabPool : MainPrefabPool;
                var wallPrefabInstance = prefabPool.Get(wallPrefab);
                wallPrefabInstance.transform.SetParent(_parent);
                wallPrefabInstance.transform.localPosition = Vector3.zero;
                wallPrefabInstance.transform.right = _buildingState.DirectionIndex <= 5 ? direction.Forward() : direction.Opposite().Forward();

                PrefabInstances.Add(wallPrefabInstance);
            }

            private void CreateSmallPostPrefabs(IEnumerable<(HexDirection, bool)> surroundingDynamicModelInfo)
            {
                foreach (var (direction, isPseudoEntity) in surroundingDynamicModelInfo)
                {
                    var prefabPool = _isPseudoEntity || isPseudoEntity ? PseudoEntityPrefabPool : MainPrefabPool;
                    var smallPostPrefabInstance = prefabPool.Get(_smallPostPrefab);
                    smallPostPrefabInstance.transform.SetParent(_parent);
                    smallPostPrefabInstance.transform.localPosition = Vector3.zero;
                    smallPostPrefabInstance.transform.rotation = direction.ToQuaternion();

                    PrefabInstances.Add(smallPostPrefabInstance);
                }
            }

            public void UpdateModel(IEnumerable<(HexDirection, bool)> surroundingDynamicModelInfo)
            {
                var surroundingDynamicModelInfoArr = surroundingDynamicModelInfo.ToArray();

                switch (surroundingDynamicModelInfoArr.Length)
                {
                    case 0:
                        CreateLargePostPrefab();
                        break;
                    case 2 when surroundingDynamicModelInfoArr[0].Item1.Opposite() == surroundingDynamicModelInfoArr[1].Item1:
                        CreateWallPrefab(surroundingDynamicModelInfoArr);
                        break;
                    default:
                        CreateLargePostPrefab();
                        CreateSmallPostPrefabs(surroundingDynamicModelInfoArr);
                        break;
                }
            }
        }

        private class Gate : IDynamicModel
        {
            public List<GameObject> PrefabInstances { get; }

            private readonly SmallHexTile _location;
            private readonly bool _isPseudoEntity;
            private readonly Transform _parent;
            private readonly GameObject _smallPostPrefab;

            public Gate(SmallHexTile location, bool isPseudoEntity, Transform parent, GameObject smallPostPrefab)
            {
                PrefabInstances = new List<GameObject>();

                _location = location;
                _isPseudoEntity = isPseudoEntity;
                _parent = parent;
                _smallPostPrefab = smallPostPrefab;
            }

            private void CreateSmallPostPrefabs(IEnumerable<(HexDirection, bool)> surroundingDynamicModelInfo)
            {
                foreach (var (direction, isPseudoEntity) in surroundingDynamicModelInfo)
                {
                    var prefabPool = _isPseudoEntity || isPseudoEntity ? PseudoEntityPrefabPool : MainPrefabPool;
                    var smallPostPrefabInstance = prefabPool.Get(_smallPostPrefab);
                    smallPostPrefabInstance.transform.SetParent(_parent);
                    smallPostPrefabInstance.transform.position = _location.ToCenterPosition(_parent.transform.position.y);
                    smallPostPrefabInstance.transform.rotation = direction.ToQuaternion();

                    PrefabInstances.Add(smallPostPrefabInstance);
                }
            }

            public void UpdateModel(IEnumerable<(HexDirection, bool)> surroundingDynamicModelInfo)
            {
                CreateSmallPostPrefabs(surroundingDynamicModelInfo);
            }
        }

        #endregion
    }
}