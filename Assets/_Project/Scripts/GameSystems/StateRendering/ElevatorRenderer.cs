using System.Collections.Generic;
using BitCraft.GameSystems.AssetManagement;
using BitCraft.Spacetime;
using UnityEngine;

namespace BitCraft
{
    public static class ElevatorRenderer
    {
        private static bool _isInitialized;
        private static Transform _objectPoolTransform;
        private static readonly Dictionary<string, GameObject> PrefabByAssetGuid = new();
        private static readonly MultiPrefabPool MainPrefabPool = new();
        private static readonly MultiPrefabPool PseudoEntityPrefabPool = new(newObjectCallback: OnPseudoEntityPrefabInstanceCreated);
        private static readonly Dictionary<SmallHexTile, ElevatorPlatform> PlatformByLocation = new();
        private static readonly Dictionary<SmallHexTile, ElevatorPlatform> PseudoPlatformByLocation = new();
        private static readonly Dictionary<ulong, ElevatorBasket> BasketByOriginPlatformEntityId = new();

        #region Private Methods

        [RuntimeInitializeOnLoadMethod]
        private static void RuntimeInitializeOnLoad()
        {
            GameInitializer.OnSubscriptionsLoaded += Init;
        }

        private static void Init()
        {
            SpacetimeService.conn.Db.LocationState.OnUpdate += LocationState_OnUpdate;
            SpacetimeService.conn.Db.PlayerUseElevatorTimer.OnInsert += PlayerUseElevatorTimer_OnInsert;
            SpacetimeService.conn.Db.PlayerUseElevatorTimer.OnDelete += PlayerUseElevatorTimer_OnDelete;

            if (_isInitialized)
            {
                return;
            }

            _isInitialized = true;
            _objectPoolTransform = new GameObject($"{nameof(ElevatorRenderer)} ObjectPool").transform;

            foreach (var elevatorDesc in SpacetimeService.conn.Db.ElevatorDesc.Iter())
            {
                LoadPrefab(elevatorDesc.TopPlatformAddress);
                LoadPrefab(elevatorDesc.BasketAddress);
                LoadPrefab(elevatorDesc.BottomPlatformAddress);
            }

            VisibleEntityManager.OnBuildingSpawned += VisibleEntityManager_OnBuildingSpawned;
            VisibleEntityManager.OnBuildingDespawning += VisibleEntityManager_OnBuildingDespawning;
            PlaceProjectSiteController.Instance.OnPlanningStarted += PlaceProjectSiteController_OnPlanningStarted;
            PlaceProjectSiteController.Instance.OnBuildPositionChanging += PlaceProjectSiteController_OnBuildPositionChanging;
            PlaceProjectSiteController.Instance.OnBuildPositionChanged += PlaceProjectSiteController_OnBuildPositionChanged;
            PlaceProjectSiteController.Instance.OnPlanningEnding += PlaceProjectSiteController_OnPlanningEnding;
        }

        private static void LoadPrefab(string address)
        {
            AddressableAssetsManager.LoadFromGuid<GameObject>(address, prefab =>
            {
                if (prefab != null)
                {
                    PrefabByAssetGuid.TryAdd(address, prefab);
                }
            });
        }

        private static void OnPseudoEntityPrefabInstanceCreated(GameObject prefabInstance)
        {
            foreach (var renderer in prefabInstance.GetComponentsInChildren<Renderer>(true))
            {
                renderer.sharedMaterial = PlaceProjectSiteController.Instance.StaticBlueprintMat;
            }
        }

        private static void VisibleEntityManager_OnBuildingSpawned(BuildingState buildingState)
        {
            if (ElevatorDesc.TryGet(buildingState.BuildingDescriptionId, out var elevatorDesc) &&
                TryGetLocation(buildingState.EntityId, out var location))
            {
                CreatePlatform(buildingState, elevatorDesc, location, false);
            }
        }

        private static void VisibleEntityManager_OnBuildingDespawning(BuildingState buildingState)
        {
            if (TryGetLocation(buildingState.EntityId, out var location))
            {
                DestroyPlatform(buildingState, location, false);
            }
        }

        private static void LocationState_OnUpdate(EventContext dbEvent, LocationState oldValue, LocationState newValue)
        {
            if (!BuildingState.TryGet(newValue.EntityId, out var buildingState) ||
                !ElevatorDesc.TryGet(buildingState.BuildingDescriptionId, out var elevatorDesc))
            {
                return;
            }

            DestroyPlatform(buildingState, oldValue.SmallHexTileCoordinates, false);
            CreatePlatform(buildingState, elevatorDesc, newValue.SmallHexTileCoordinates, false);
        }

        private static void PlaceProjectSiteController_OnPlanningStarted()
        {
            var buildingState = PlaceProjectSiteController.CurrentPseudoEntity.BuildingState;
            var location = PlaceProjectSiteController.CurrentPseudoEntity.Location;

            if (PlaceProjectSiteController.CurrentPseudoEntity.MovedEntityId != 0 &&
                PlatformByLocation.TryGetValue(location, out var movedPlatform) &&
                PlatformByLocation.TryGetValue(location.Neighbor(buildingState.Direction), out var neighborPlatform))
            {
                movedPlatform.SetRopeActive(false);
                neighborPlatform.SetRopeActive(false);
            }

            if (buildingState != null && ElevatorDesc.TryGet(buildingState.BuildingDescriptionId, out var elevatorDesc))
            {
                CreatePlatform(buildingState, elevatorDesc, location, true);
            }
        }

        private static void PlaceProjectSiteController_OnBuildPositionChanging()
        {
            var buildingState = PlaceProjectSiteController.CurrentPseudoEntity.BuildingState;
            var location = PlaceProjectSiteController.CurrentPseudoEntity.Location;

            if (buildingState != null && ElevatorDesc.TryGet(buildingState.BuildingDescriptionId, out _))
            {
                DestroyPlatform(buildingState, location, true);
            }
        }

        private static void PlaceProjectSiteController_OnBuildPositionChanged()
        {
            var buildingState = PlaceProjectSiteController.CurrentPseudoEntity.BuildingState;
            var location = PlaceProjectSiteController.CurrentPseudoEntity.Location;

            if (buildingState != null && ElevatorDesc.TryGet(buildingState.BuildingDescriptionId, out var elevatorDesc))
            {
                CreatePlatform(buildingState, elevatorDesc, location, true);
            }
        }

        private static void PlaceProjectSiteController_OnPlanningEnding(bool hasBeenBuilt)
        {
            var buildingState = PlaceProjectSiteController.CurrentPseudoEntity.BuildingState;
            var location = PlaceProjectSiteController.CurrentPseudoEntity.Location;

            if (PlaceProjectSiteController.CurrentPseudoEntity.MovedEntityId != 0 &&
                TryGetLocation(PlaceProjectSiteController.CurrentPseudoEntity.MovedEntityId, out var originalLocation) &&
                (!hasBeenBuilt || location == originalLocation) &&
                PlatformByLocation.TryGetValue(originalLocation, out var movedPlatform) &&
                PlatformByLocation.ContainsKey(originalLocation.Neighbor(buildingState.Direction)))
            {
                movedPlatform.SetRopeActive(true);
            }

            if (buildingState != null && ElevatorDesc.TryGet(buildingState.BuildingDescriptionId, out _))
            {
                DestroyPlatform(buildingState, location, true);
            }
        }

        private static void PlayerUseElevatorTimer_OnInsert(EventContext dbEvent, PlayerUseElevatorTimer insertedValue)
        {
            if (!MainSceneController.Shared.VisibleEntityManager.Players.TryGetValue(insertedValue.PlayerEntityId, out var player) ||
                !TryGetLocation(insertedValue.OriginPlatformEntityId, out var originPlatformLocation) ||
                !TryGetLocation(insertedValue.DestinationPlatformEntityId, out var destinationPlatformLocation) ||
                !PlatformByLocation.TryGetValue(originPlatformLocation, out var originPlatform) ||
                !PlatformByLocation.TryGetValue(destinationPlatformLocation, out var destinationPlatform) ||
                !TryGetBuildingState(insertedValue.OriginPlatformEntityId, out var buildingState) ||
                !ElevatorDesc.TryGet(buildingState.BuildingDescriptionId, out var elevatorDesc) ||
                !TryGetPrefab(elevatorDesc.BasketAddress, out var basketPrefab))
            {
                return;
            }

            if (player.IsLocalPlayer)
            {
                LocalPlayerAction.BlockMovement = true;
            }

            originPlatform.SetRopeActive(false);
            originPlatform.StartRotatingPulleyWheels();
            destinationPlatform.SetRopeActive(false);
            destinationPlatform.StartRotatingPulleyWheels();

            var elevatorBasket = MainPrefabPool.Get(basketPrefab).GetComponent<ElevatorBasket>();
            elevatorBasket.StartTraversal(player, originPlatform, destinationPlatform, insertedValue.ScheduledAt.EndTime());
            BasketByOriginPlatformEntityId.Add(insertedValue.OriginPlatformEntityId, elevatorBasket);
        }

        private static void PlayerUseElevatorTimer_OnDelete(EventContext dbEvent, PlayerUseElevatorTimer deletedValue)
        {
            if (!MainSceneController.Shared.VisibleEntityManager.Players.TryGetValue(deletedValue.PlayerEntityId, out var player) ||
                !TryGetLocation(deletedValue.OriginPlatformEntityId, out var originPlatformLocation) ||
                !TryGetLocation(deletedValue.DestinationPlatformEntityId, out var destinationPlatformLocation) ||
                !PlatformByLocation.TryGetValue(originPlatformLocation, out var originPlatform) ||
                !PlatformByLocation.TryGetValue(destinationPlatformLocation, out var destinationPlatform) ||
                !BasketByOriginPlatformEntityId.TryGetValue(deletedValue.OriginPlatformEntityId, out var elevatorBasket))
            {
                return;
            }

            player.RefreshPosition();

            if (player.IsLocalPlayer)
            {
                LocalPlayerAction.BlockMovement = false;
            }

            elevatorBasket.StopTraversal(player, destinationPlatform);
            originPlatform.SetRopeActive(true);
            originPlatform.StopRotatingPulleyWheels();
            destinationPlatform.StopRotatingPulleyWheels();

            MainPrefabPool.Release(elevatorBasket.gameObject);
            elevatorBasket.transform.SetParent(_objectPoolTransform);
            BasketByOriginPlatformEntityId.Remove(deletedValue.OriginPlatformEntityId);
        }

        private static void CreatePlatform(BuildingState buildingState, ElevatorDesc elevatorDesc, SmallHexTile location, bool isPseudoEntity)
        {
            var neighbor = location.Neighbor(buildingState.Direction);
            if (neighbor.IsCorner)
            {
                TryCreatePlatform(buildingState.EntityId, elevatorDesc.BottomPlatformAddress, isPseudoEntity, out _);
                return;
            }

            var elevation = TerrainChunks.GetElevation(location);
            var neighborElevation = TerrainChunks.GetElevation(neighbor);
            var elevationDelta = neighborElevation - elevation;

            if (!TryCreatePlatform(buildingState.EntityId, elevationDelta >= 0 ? elevatorDesc.BottomPlatformAddress : elevatorDesc.TopPlatformAddress, isPseudoEntity, out var elevatorPlatform))
            {
                return;
            }

            if (elevationDelta != 0 && PlatformByLocation.TryGetValue(neighbor, out var otherElevatorPlatform))
            {
                otherElevatorPlatform.InitRopeLength(elevatorPlatform);
                elevatorPlatform.InitRopeLength(otherElevatorPlatform);
                elevatorPlatform.SetRopeActive(true);
            }

            var dictionary = isPseudoEntity ? PseudoPlatformByLocation : PlatformByLocation;
            dictionary.Add(location, elevatorPlatform);
        }

        private static bool TryCreatePlatform(ulong entityId, string prefabAddress, bool isPseudoEntity, out ElevatorPlatform elevatorPlatform)
        {
            if (!TryGetParent(entityId, isPseudoEntity, out var parent) ||
                !TryGetPrefab(prefabAddress, out var platformPrefab))
            {
                elevatorPlatform = null;
                return false;
            }

            var prefabPool = isPseudoEntity ? PseudoEntityPrefabPool : MainPrefabPool;
            elevatorPlatform = prefabPool.Get(platformPrefab).GetComponent<ElevatorPlatform>();

            if (elevatorPlatform == null)
            {
                Debug.LogError($"Failed to render elevator - platform does not have {nameof(ElevatorPlatform)} component");
                return false;
            }

            var transform = elevatorPlatform.transform;
            transform.SetParent(parent);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;

            return true;
        }

        private static void DestroyPlatform(BuildingState buildingState, SmallHexTile location, bool isPseudoEntity)
        {
            var dictionary = isPseudoEntity ? PseudoPlatformByLocation : PlatformByLocation;
            if (!dictionary.TryGetValue(location, out var platform))
            {
                return;
            }

            var neighbor = location.Neighbor(buildingState.Direction);
            if (!isPseudoEntity && PlatformByLocation.TryGetValue(neighbor, out var otherElevatorPlatform))
            {
                otherElevatorPlatform.SetRopeActive(false);
            }

            var prefabPool = isPseudoEntity ? PseudoEntityPrefabPool : MainPrefabPool;

            platform.SetRopeActive(false);
            platform.transform.SetParent(_objectPoolTransform);
            prefabPool.Release(platform.gameObject);
            dictionary.Remove(location);
        }

        private static bool TryGetBuildingState(ulong entityId, out BuildingState buildingState)
        {
            if (BuildingState.TryGet(entityId, out buildingState))
            {
                return true;
            }

            Debug.LogError($"Failed to render elevator - BuildingState is null for EntityId: {entityId}");
            return false;
        }

        private static bool TryGetLocation(ulong entityId, out SmallHexTile location)
        {
            if (LocationState.TryGet(entityId, out var locationState))
            {
                location = locationState.SmallHexTileCoordinates;
                return true;
            }

            Debug.LogError($"Failed to render elevator - LocationState is null for EntityId: {entityId}");
            location = default;
            return false;
        }

        private static bool TryGetParent(ulong entityId, bool isPseudoEntity, out Transform parent)
        {
            if (isPseudoEntity)
            {
                parent = PlaceProjectSiteController.Instance.Feature?.Model.transform;
                if (parent != null)
                {
                    return true;
                }

                Debug.LogError($"Failed to render elevator - PlaceProjectSiteController model is null for PseudoEntity");
                return false;
            }

            if (MainSceneController.Shared.VisibleEntityManager.Buildings.TryGetValue(entityId, out var entity) && entity != null)
            {
                parent = entity.Model.transform;
                return true;
            }

            Debug.LogError($"Failed to render elevator - VisibleEntity is null for EntityId: {entityId}");
            parent = null;
            return false;
        }

        private static bool TryGetPrefab(string assetName, out GameObject prefab)
        {
            if (PrefabByAssetGuid.TryGetValue(assetName, out prefab) && prefab != null)
            {
                return true;
            }

            Debug.LogError($"Failed to render elevator - Asset is not addressable: {assetName}");
            return false;
        }

        #endregion
    }
}