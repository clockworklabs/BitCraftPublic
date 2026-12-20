using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft;
using BitCraft.Multiplatform;
using BitCraft.Tools;
using UnityEngine;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using RishUI.MemoryManagement;
using SpacetimeDB;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Global = BitCraft.Global;

// NOTE! No UI in the MainSceneController! Publish an event to the UIController.Shared instead.
public class MainSceneController : MonoBehaviour
{
    [SerializeField]
    private Camera _camera;
    public Camera Camera => _camera;

    [SerializeField]
    private CameraController _cameraController;
    public CameraController CameraController => _cameraController;

    [SerializeField]
    private PlaceProjectSiteController _placeProjectSiteController;

    [SerializeField]
    private VisibleEntityManager _visibleEntityManager;
    public VisibleEntityManager VisibleEntityManager => _visibleEntityManager;

    [SerializeField]
    private HexTerrain _hexTerrainPrefab;
    public HexTerrain HexTerrain { get; private set; }

    [SerializeField]
    private WorldMap _mapMeshBuilderPrefab;
    private WorldMap _mapMeshBuilder;
    public WorldMap MapMeshBuilder => _mapMeshBuilder;

    [SerializeField]
    private DetailManager[] _detailManagers;

    [SerializeField]
    private HexTerrainData _hexTerrainData;
    public HexTerrainData HexTerrainData => _hexTerrainData;

    [SerializeField, Tooltip("GPUInstancerPrefabManager used to draw the hex terrain. Leave empty (or without GPU Instancer installed) to use the built-in instanced renderer.")]
    private MonoBehaviour _gpuInstancerPrefabManager;

    [SerializeField]
    private SpacetimeDBNetworkManager _spacetimeDBNetworkManager;

    public SpacetimeDBNetworkManager SpacetimeDBNetworkManager => _spacetimeDBNetworkManager;

    private bool HexTerrainDataInitialized { get; set; }

    public bool BuildMode { get; private set; } = false;

    // Destination Flag on map
    public bool DestinationSet { get; private set; }
    public SmallHexTile Destination { get; private set; }

    public static MainSceneController Shared { get; private set; }

    private LargeHexTile _sceneCenterTerrainCoordinates;

    public delegate void ExperienceGainedDelegate(string skillName, int amount);
    public static event ExperienceGainedDelegate OnExperienceGained;

    public static CustomCoroutineRunner CoroutineRunner { get; private set; } = new CustomCoroutineRunner();

    private void Awake()
    {
        if (Shared == null)
        {
            Shared = this;
        }
        else if (Shared != this)
        {
            Destroy(gameObject);
        }
    }

    private void OnDestroy()
    {
        if (HexTerrainDataInitialized)
        {
            SubscriptionQueries.OnSubscriptionsUpdated -= RefreshSubscribedTerrain;
            SpacetimeService.conn.Db.TerrainChunkState.OnDelete -= OnTerrainChunkDelete;
            SpacetimeService.conn.Db.TerrainChunkState.OnInsert -= OnTerrainChunkInsert;
            SpacetimeService.conn.Db.TerrainChunkState.OnUpdate -= TerrainChunk_OnUpdate;
        }
        if (Player.Local != null)
        {
            SpacetimeService.conn.Db.AdminBroadcast.OnUpdate -= AdminBroadcast_OnUpdate;
            SpacetimeService.global.Db.AdminBroadcast.OnUpdate -= AdminBroadcast_OnUpdate;
            SpacetimeService.conn.Db.PlayerSignedOutEvent.OnInsert -= PlayerSignedOutEvent_OnInsert;
            SpacetimeService.conn.Db.MobileEntityState.OnUpdate -= PlayerLocationStateUpdate;
            SpacetimeService.conn.Db.ExplorationChunksStateV2.OnUpdate -= ExplorationChunksState_OnUpdate;
            Player.Local.OnPlayerLargeTileChanged -= OnPlayerLargeTileChanged;
        }
    }
    private void AdminBroadcast_OnUpdate(EventContext dbEvent, AdminBroadcast oldValue, AdminBroadcast newValue)
    {
        OnAdminBroadcast(newValue.SignOut, newValue.Title, newValue.Message);
    }

    private void AdminBroadcast_OnUpdate(Global.EventContext dbEvent, Global.AdminBroadcast oldValue, Global.AdminBroadcast newValue)
    {
        OnAdminBroadcast(newValue.SignOut, newValue.Title, newValue.Message);
    }

    private void OnAdminBroadcast(bool signOut, string title, string message)
    {
        if (signOut)
        {
            //Immediately disconnect from server
            SpacetimeService.conn.Disconnect();
        }
        using (ManagedContext.New())
        {
            UIState.ShowTakeover(new SimpleTakeover
            {
                title = title,
                message = message,
                showCancel = false,
                submitText = signOut ? "Quit" : "Okay",
                submitAction = () =>
                {
                    if (signOut) GameInitializer.Shared.Quit();
                }
            });
        }
    }

    private void PlayerSignedOutEvent_OnInsert(EventContext _, PlayerSignedOutEvent signOutEvent)
    {
        SpacetimeService.conn.Disconnect();

        var (title, message) = signOutEvent.Reason switch
        {
            PlayerSignedOutReason.Inactivity => ("Signed out", "You have been signed out for being inactive for over 30 minutes."),
            _ => ("You were signed out", "You were signed out. The server may be undergoing maintenance. Please try reconnecting in a few minutes."),
        };

        using (ManagedContext.New())
        {
            UIState.ShowTakeover(new BitCraft.UI.Randy.SimpleTakeover
            {
                title = title,
                message = message,
                showCancel = false,
                submitText = "Logout",
                submitAction = GameInitializer.Shared.DisconnectToTitleScreen
            });
        }
    }

    public void EarlyInit()
    {
        _mapMeshBuilder = Instantiate(_mapMeshBuilderPrefab);
        MapMeshBuilder.SetActive(false);
    }

    public void Init()
    {
        if (!HexTerrainDataInitialized)
        {
            HexTerrainData.ResetSubscribedTerrain();
            HexTerrainDataInitialized = true;
            SubscriptionQueries.OnSubscriptionsUpdated += RefreshSubscribedTerrain;
        }
        else
        {
            HexTerrainData.RefreshSubscribedTerrain();
        }
        SpacetimeService.conn.Db.TerrainChunkState.OnDelete -= OnTerrainChunkDelete;
        SpacetimeService.conn.Db.TerrainChunkState.OnDelete += OnTerrainChunkDelete;
        SpacetimeService.conn.Db.TerrainChunkState.OnInsert += OnTerrainChunkInsert;

        // Add all the chunks we've already recieved
        foreach (var chunk in SpacetimeService.conn.Db.TerrainChunkState.Iter())
        {
            ChunkAppeared(chunk);
        }

        if (GameInitializer.IsFirstInit)
        {
            UserPrefs.DisplayMode.ValueChanged += SetDisplayMode;
            UserPrefs.Resolution.ValueChanged += SetResolution;
            UserPrefs.VerticalSync.ValueChanged += SetEnableVSync;
            UserPrefs.Quality.ValueChanged += SetQualityLevel;
            UserPrefs.ShadowSoftness.ValueChanged += SetShadowSoftness;
        }

        SetEnableVSync(UserPrefs.VerticalSync);
        SetQualityLevel(UserPrefs.Quality);

        if (GameInitializer.IsFirstInit)
        {
            HexTerrain = Instantiate(_hexTerrainPrefab);
            //HexTerrain.Init(HexTerrainData, Player.Local.FloatCoordinates.ParentLargeTile, HexTerrainRadius, Parameters.Values.TerrainDrawDistanceUltra);
        }

        VisibleEntityManager.Init(Player.Local);
        foreach (var terrainChunk in SpacetimeService.conn.Db.TerrainChunkState.Iter())
        {
            HexTerrainData.SetChunkData(terrainChunk);
        }

        SpacetimeService.conn.Db.AdminBroadcast.OnUpdate += AdminBroadcast_OnUpdate;
        SpacetimeService.global.Db.AdminBroadcast.OnUpdate += AdminBroadcast_OnUpdate;
        SpacetimeService.conn.Db.PlayerSignedOutEvent.OnInsert += PlayerSignedOutEvent_OnInsert;
        SpacetimeService.conn.Db.MobileEntityState.OnUpdate += PlayerLocationStateUpdate;
        SpacetimeService.conn.Db.ExplorationChunksStateV2.OnUpdate += ExplorationChunksState_OnUpdate;

        SpacetimeService.conn.Db.ExperienceState.OnUpdate += ExperienceTable_OnUpdate;

        SpacetimeService.conn.Db.TerrainChunkState.OnUpdate += TerrainChunk_OnUpdate;

        // Camera
        SetCameraTopDownMode(!UserPrefs.FreeCamEnabled);

        if (GameInitializer.IsFirstInit)
        {
            PlayerActionController.Shared.Init();
            WindMapOverlayManager.Instance.Initialize();
#if !BITCRAFT_PRODUCTION
            CheatModes.Init();
#endif
        }

        VisibleEntityManager.OnInitComplete();
    }

    public void InitializeHexTerrain()
    {
        if (GameInitializer.IsFirstInit)
        {
            HexTerrain.Init(HexTerrainData, _gpuInstancerPrefabManager, Player.Local.FloatCoordinates.ParentLargeTile, Mathf.Min(UserPrefs.EntityRadius + 10, 31)); //Cap this to 31 since we need FootprintTileState and LocationState for rendering the grass correctly and we only subscribe to a radius of 1 for these.
        }
        else
        {
            HexTerrain.ForceRefresh();
        }
        Player.Local.OnPlayerLargeTileChanged -= OnPlayerLargeTileChanged;
        Player.Local.OnPlayerLargeTileChanged += OnPlayerLargeTileChanged;
        TreeTopVisibility.RefreshHidden();
    }

    public void SetEnableVSync(bool enableVSync)
    {
        QualitySettings.vSyncCount = enableVSync ? 1 : 0;
    }

    public void SetQualityLevel(UserPrefs.QualityOption qualityOption)
    {
        QualitySettings.SetQualityLevel((int)qualityOption);
        SetShadowSoftness(UserPrefs.ShadowSoftness);
    }

    public void SetShadowSoftness(float softness)
    {
        var clampedSoftness = Mathf.Clamp01(softness);
        var useSoftShadows = clampedSoftness > 0f;
        var cascadeCount = clampedSoftness switch
        {
            < 0.34f => 4,
            < 0.67f => 3,
            _ => 2,
        };

        var softShadowQuality = clampedSoftness switch
        {
            < 0.34f => SoftShadowQuality.Low,
            < 0.67f => SoftShadowQuality.Medium,
            _ => SoftShadowQuality.High,
        };

        var renderPipelineAsset =
            QualitySettings.renderPipeline as UniversalRenderPipelineAsset ??
            GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (renderPipelineAsset != null)
        {
            renderPipelineAsset.shadowCascadeCount = cascadeCount;
        }

        foreach (var light in FindObjectsOfType<Light>(true))
        {
            if (light == null || light.shadows == LightShadows.None)
            {
                continue;
            }

            light.shadows = useSoftShadows ? LightShadows.Soft : LightShadows.Hard;
            var additionalLightData = light.GetUniversalAdditionalLightData();
            additionalLightData.softShadowQuality = softShadowQuality;
        }
    }

    public void RefreshHexTerrain(Action onTerrainUpdateFinished = null)
    {
        HexTerrain.SetMeshesEnabled(Dimensions.CurrentDimension.DimensionType == DimensionType.Overworld);
        HexTerrain.ForceRefresh(onTerrainUpdateFinished);
    }

    private static void SetDisplayMode(FullScreenMode displayMode)
    {
        var resolution = UserPrefs.Resolution.Value;

        Screen.SetResolution(resolution.width, resolution.height, displayMode, resolution.refreshRateRatio);
    }

    private static void SetResolution(Resolution resolution)
    {
        var displayMode = UserPrefs.DisplayMode.Value;

        Screen.SetResolution(resolution.width, resolution.height, displayMode, resolution.refreshRateRatio);
    }

    public bool EntityIsVisible(SmallHexTile coordinates)
    {
        return VisibleEntityManager.EntityIsVisible(coordinates, _sceneCenterTerrainCoordinates, UserPrefs.EntityRadius);
    }

    public bool EntityIsVisible(LargeHexTile coordinates)
    {
        return VisibleEntityManager.EntityIsVisible(coordinates, _sceneCenterTerrainCoordinates, UserPrefs.EntityRadius);
    }

    public void OnTerrainChunkInsert(EventContext dbEvent, TerrainChunkState newChunk)
    {
        ChunkAppeared(newChunk);
    }

    private void RefreshSubscribedTerrain() => HexTerrainData.RefreshSubscribedTerrain();

    private void OnTerrainChunkDelete(EventContext dbEvent, TerrainChunkState chunk)
    {
        HexTerrainData.RefreshSubscribedTerrain();
    }

    public void ChunkAppeared(TerrainChunkState chunk)
    {
        HexTerrainData.SetChunkData(chunk);
    }

    public bool Raycast(Ray ray, out HexRaycastResult result, int maxSteps = 1000, float maxDist = 1000)
    {
        return HexTerrain.Raycast(ray, Dimensions.CurrentDimensionId, out result, true, maxSteps, maxDist);
    }

    public bool RaycastPhysicsForPlayerAction(Ray inputRay, out RaycastHit hit, int layer, float raycastDistance = 1000)
    {
        hit = new RaycastHit();
        return Physics.Raycast(inputRay, out hit, raycastDistance, layer);
    }

    public List<(IEntity entity, RaycastHit hit)> RaycastEntitiesForPlayerAction(Ray inputRay, int layer, float raycastDistance)
    {
        // Retain each entity's nearest collider, then show the nearest entities first.
        return Physics.RaycastAll(inputRay, raycastDistance, layer)
            .Where(hit => hit.collider != null)
            .Select(hit => (entity: hit.collider.GetComponentInParent<IEntity>(), hit))
            .Where(candidate => candidate.entity != null && candidate.entity.EntityId != 0)
            .GroupBy(candidate => candidate.entity.EntityId)
            .Select(group => group.OrderBy(candidate => candidate.hit.distance).First())
            .OrderBy(candidate => candidate.hit.distance)
            .ThenBy(candidate => candidate.entity.EntityId)
            .ToList();
    }

    public void ReInit()
    {
        var despawnLocalPlayer = false;
        VisibleEntityManager.Clear(despawnLocalPlayer);
        VisibleEntityManager.ForceRefresh();
    }

    public void SetCameraTopDownMode(bool topDownModeEnabled)
    {
        _cameraController.SetTopDownMode(topDownModeEnabled);
    }

    private void OnPlayerLargeTileChanged(Player player, LargeHexTile prevTile, LargeHexTile newTile)
    {
        // Update visible entities and terrain
        _sceneCenterTerrainCoordinates = newTile;
        HexTerrain.ChangeOrigin(newTile);
        VisibleEntityManager.OnPlayerMoved();
        TreeTopVisibility.RefreshHidden();
        foreach (var detailManager in _detailManagers)
        {
            detailManager.Render(newTile.Coordinates, UserPrefs.EntityRadius);
        }
    }

    public static void EnterPlayerHousing(ulong ownerEntityId)
    {
        if (!PlayerHousingState.TryGet(ownerEntityId, out var playerHousing)) return;
        Player.Local.StopMove();
        var network = SpacetimeService.conn.Db.DimensionNetworkState.EntityId.Find(playerHousing.NetworkEntityId);
        Dimensions.OnBeforeTeleport(network.EntranceDimensionId);
        SpacetimeService.conn.Reducers.PlayerHousingEnter(new PlayerHousingEnterRequest { BuildingEntityId = playerHousing.EntranceBuildingEntityId, OwnerEntityId = ownerEntityId });
    }

    public void SetHome(BuildingState building)
    {
        if (building.Description.HasCategory(BuildingCategory.Residential))
        {
            using (ManagedContext.New())
            {
                UIState.ShowTakeover(new SimpleTakeover
                {
                    title = "Change home",
                    message = "Are you sure you want to change your home location?",
                    submitText = "Yes",
                    submitAction = () => RequestManager.Shared.SetHome(building.EntityId),
                    showCancel = true
                });
            }
        }
    }


    public void UsePortal(ulong entityId)
    {
        var portal = PortalState.TryGet(entityId);
        if (portal != null)
        {
            if (portal.Enabled)
            {
                Dimensions.OnBeforeTeleport(portal.DestinationDimension);
                RequestManager.Shared.EnterPortal(entityId);
            }
            else
            {
                if (BuildingState.TryGet(entityId, out var buildingState) &&
                    buildingState.Description.IsRuins)
                {
                    UIState.ShowBannerNotification("This ruin is collapsed and is not accessible right now.", NotificationSeverity.ActionDenied);
                }
            }
        }
    }

    private void PlayerLocationStateUpdate(EventContext dbEvent, MobileEntityState oldValue, MobileEntityState newValue)
    {
        if (oldValue.EntityId != Player.LocalEntityId)
        {
            return;
        }

        if (DestinationSet && Player.Local.FloatCoordinates.DistanceTo(Destination) < 5)
        {
            //Remove marker
            LocalPlayerAction.SetDestinationMarker(null);
        }
    }

    private void ExplorationChunksState_OnUpdate(EventContext dbEvent, ExplorationChunksStateV2 oldValue, ExplorationChunksStateV2 newValue)
    {
        if (oldValue.EntityId != Player.LocalEntityId)
        {
            return;
        }

        // Exploration
        if (oldValue.ExploredChunksCount < newValue.ExploredChunksCount)
        {
            var achievementWorldChunkCount = RegionExplorationInfo.AchievementWorldChunkCount;
            var achievementExploredChunksCount = newValue.AchievementExploredChunksCount > oldValue.AchievementExploredChunksCount;

            if (achievementExploredChunksCount && achievementWorldChunkCount > 0 && newValue.AchievementExploredChunksCount >= achievementWorldChunkCount)
            {
                UIState.ShowBannerNotification("You uncovered the entire WORLD!!", NotificationSeverity.Info);
            }
            else if (achievementExploredChunksCount)
            {
                var percentUncovered = newValue.AchievementExploredChunksCount / (float)achievementWorldChunkCount;
                var uncovered = $"{percentUncovered * 100:N2}";
                UIState.ShowBannerNotification($"You uncovered new land! ({{0}}% explored)|~{uncovered}", NotificationSeverity.Info);
            }
            else
            {
                UIState.ShowBannerNotification("You uncovered new land!", NotificationSeverity.Info);
            }
        }
    }

    private void ExperienceTable_OnUpdate(EventContext dbEvent, ExperienceState oldValue, ExperienceState newValue)
    {
        if (!Player.IsLocal(oldValue.EntityId))
        {
            return;
        }

        var previousStacks = oldValue.ExperienceStacks;
        var newStacks = newValue.ExperienceStacks;

        for (var i = 0; i < previousStacks.Count; i++)
        {
            var prevValue = previousStacks[i].Quantity;
            var curValue = newStacks[i].Quantity;
            if (curValue > prevValue)
            {
                OnExperienceGained?.Invoke(newStacks[i].Skill.Name, curValue - prevValue);
            }
        }
    }

    public void TerrainChunk_OnUpdate(EventContext dbEvent, TerrainChunkState oldValue, TerrainChunkState newValue)
    {
        HexTerrainData.SetChunkData(newValue);
        // DAB Note: This might be slow, alternative is to go back to a reducer handler
        foreach (var coord in newValue.GetAllCoordinates())
        {
            var offsetCoord = coord.ToOffsetCoordinates();
            var oldElevation = oldValue.GetElevation(offsetCoord);
            var newElevation = newValue.GetElevation(offsetCoord);
            if (oldElevation != newElevation)
            {
                var terrainCoordinates = new LargeHexTile(offsetCoord);
                VisibleEntityManager.OnTileTerraformed(terrainCoordinates);
            }
        }
    }

    public void BeginConstructionMode(SmallHexTile target, ConstructionRecipeDesc constructionRecipe, ResourcePlacementRecipeDesc resourcePlacementRecipe, ulong siteEntityId = 0)
    {
        if (siteEntityId != 0)
        {
            LocalPlayerAction.PlaceProjectSite(target, HexDirection.Ne, constructionRecipe, resourcePlacementRecipe, siteEntityId);
            return;
        }

        BuildMode = true;
        if (constructionRecipe != null)
        {
            _placeProjectSiteController.Init(constructionRecipe.Building, target.Coordinates, constructionRecipe: constructionRecipe);
        }
        if (resourcePlacementRecipe != null)
        {
            _placeProjectSiteController.Init(resourcePlacementRecipe.Resource, target.Coordinates, resourcePlacementRecipe: resourcePlacementRecipe);
        }
    }

    public void BeingDeployMode(SmallHexTile target, int deployableId, Vector2Int minMaxRange, Action<SmallHexTile, HexDirection, int> OnCompleteAction)
    {
        UIState.Close(ModalType.Vault);
        BuildMode = true;
        _placeProjectSiteController.Init(DeployableDesc.Get(deployableId), target.Coordinates, minMaxRange, OnCompleteAction);
    }

    public void BeginPlaceablePlacementMode(SmallHexTile target, PlaceablePlacementDesc placeablePlacementDesc, Action<SmallHexTile, HexDirection> onCompleteAction, bool massPlace = false)
    {
        BuildMode = true;
        _placeProjectSiteController.Init(placeablePlacementDesc, target.Coordinates, onCompleteAction, massPlace);
    }


    public void ResumeConstructionMode()
    {
        BuildMode = true;
        _placeProjectSiteController.ResumeInput();
    }


    public string ValidateConstruction(out bool entranceWarning, out bool destroyResourcesWarning)
    {
        entranceWarning = false;
        var err = _placeProjectSiteController.IsValidPlacement(out destroyResourcesWarning);
        if (err != null)
        {
            return err;
        }
        err = _placeProjectSiteController.IsValidDimension();
        if (err != null)
        {
            return err;
        }
        err = _placeProjectSiteController.IsValidClaim();
        if (err != null)
        {
            return err;
        }
        entranceWarning = !_placeProjectSiteController.IsValidEntrance();

        return null;
    }

    public void PlaceProjectSite(bool success, ConstructionRecipeDesc constructionRecipe, ResourcePlacementRecipeDesc resourcePlacementRecipe, ulong siteEntityId)
    {
        if (success)
        {
            var (coordinates, direction) = _placeProjectSiteController.Build();
            LocalPlayerAction.PlaceProjectSite(coordinates, direction, constructionRecipe, resourcePlacementRecipe, siteEntityId);
        }
        else if (BuildMode)
        {
            _placeProjectSiteController.Cancel();
        }
        BuildMode = false;
        _placeProjectSiteController.EndInput();
    }


    public void BeginBuildingMoveMode(SmallHexTile start, ulong buildingEntityId, BuildingState buildingState)
    {
        BuildMode = true;
        _placeProjectSiteController.Init(buildingState.Description, start.Coordinates, buildingEntityId);
    }

    public (SmallHexTile, HexDirection) GetProjectSitePlacement()
    {
        return _placeProjectSiteController.Placement();
    }

    public void EndBuildingMoveMode(bool success, ulong buildingEntityId)
    {
        if (success)
        {
            var (coordinates, direction) = _placeProjectSiteController.Build();
            LocalPlayerAction.MoveBuilding(buildingEntityId, coordinates, direction);
        }
        else
        {
            _placeProjectSiteController.Cancel();
        }

        // Border is already decremented thanks to OnPlanningEnded
        BuildMode = false;
        _placeProjectSiteController.EndInput();
    }

    void OnApplicationFocus(bool focus)
    {
        RequestManager.Shared?.PausePlayTimer(!focus);
        FPSCapController.UpdateFocusState(focus);

        if (UserPrefs.ToggleBackgroundModeOnFocus && !GameInitializer.Shared.IsLoading)
        {
            if (focus)
            {
                BackgroundModeManager.Disable();
                return;
            }

            BackgroundModeManager.Enable();
        }
    }

    void OnApplicationPause(bool pause)
    {
        RequestManager.Shared?.PausePlayTimer(pause);
        FPSCapController.UpdateFocusState(!pause);
    }

    private void Update()
    {
        CoroutineRunner.Tick();
    }
}