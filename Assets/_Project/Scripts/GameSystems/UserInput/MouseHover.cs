using System;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft;
using BitCraft.UI;
using BitCraft.UI.Randy;
using BitCraft.VFX;
using Sappy;
using UnityEngine.InputSystem;

public class MouseHover : MonoBehaviour
{
    private static SapStem<ulong> OnEntityHoveredStem { get; } = new();
    public static SapTargets<ulong> OnEntityHovered => OnEntityHoveredStem.Targets;

    [SerializeField]
    private LineRenderer _lineRenderer;

    private Camera _camera;

    private const float MaxRaycastDistance = UserPrefs.MaxRenderDistance * HexMetrics.TerrainOuterRadius * 2;
    public static bool CombatMode { get; private set; }

    public static MouseHover Shared { get; private set; }
    public static bool HasHoveredEntity => HoveredEntityId > 0;
    private static ulong _hoveredEntityId;
    public static ulong HoveredEntityId
    {
        get => _hoveredEntityId;
        private set
        {
            if (_hoveredEntityId == value) return;
            _hoveredEntityId = value;
            OnEntityHoveredStem.Send(value);
        }
    }
    public static Vector3? HoveredHitPoint { get; private set; }
    public static FloatHexTile HoveredEntityLocation { get; private set; }

    public float UpdateDelay = .1f;
    private float _updateTimer = 0f;

    private CursorType _newCursorType = CursorType.Normal;
    private ulong HighlightedClaim;

    private VfxInstance[] _cliffIndicators;
    private bool _freezeHoverData;

    private static Dictionary<int, CursorType> _resourceCursors = null;
    private static SmallHexTile _lineRendererCenter;
    private static readonly List<Vector3> LineRendererPositions = new();

    private int _raycastLayer;

    private void Start()
    {
        _camera = Camera.main;
        Shared = this;
        GameInitializer.onLoadingProgress += (f, _) =>
        {
            DynamicCursor.Reset();
            enabled = false;
            if (f >= 1f)
            {
                // After teleporting or dying, there's an extra delay where the screen persists to see the filled loading bar. Wait a bit before re-enabling dynamic cursor.
                StartCoroutine(ReEnable(0.5f));
                BuildExtractionTable();
            }
        };

        _raycastLayer =
            LayerMask.GetMask("BuildingColliders", "ResourceColliders", "CharacterCollider", "EnemyColliders");

        _cliffIndicators = new VfxInstance[4];
        for (int i = 0; i < 4; i++)
        {
            _cliffIndicators[i] = ClimbIndicator.SpawnIndicator((ClimbIndicator.IndicatorType)i);
            _cliffIndicators[i].gameObject.SetActive(false);
        }

        WorldspaceTooltipInput.OnActiveChanged += WorldspaceTooltipInput_OnActiveChanged;
        PopupEvents.OnPopupOpen += OnPopupOpen;
        App.OnContextMenuOpen += OnContextMenu; // OnPopupClose has a delay to it, this event is more instant.
    }

    private IEnumerator ReEnable(float delay)
    {
        yield return new WaitForSeconds(delay);
        enabled = true;
    }

    private HexCoordinates RawGroundCoordinates { get; set; }
    private HexCoordinates ModifiedGroundCoordinates { get; set; }

    private HexCoordinates _unset = new HexCoordinates(-1, -1, 0);

    private Vector3 _displayedMousePosition;

    private readonly List<IOutline> _outlines = new();
    private readonly List<IOutline> _candidateOutlines = new();

    public bool GetBuildingGroundCoordinates(out HexCoordinates coord)
    {
        coord = RawGroundCoordinates;
        return coord != _unset;
    }

    void Update()
    {
        if (MainSceneController.Shared.CameraController.ShowingMap)
        {
            if (_newCursorType != CursorType.Normal)
            {
                _newCursorType = CursorType.Normal;
                DynamicCursor.Set(_newCursorType);
            }
            return;
        }

        if (_updateTimer > 0)
        {
            _updateTimer -= Time.deltaTime;
        }

        if (_updateTimer > 0 &&
            _displayedMousePosition == Input.mousePosition ||

            Player.Local == null ||
            Player.Local.State == null) return;

        _updateTimer = UpdateDelay;

        if (_freezeHoverData)
        {
            return;
        }

        HoveredEntityId = 0;
        HoveredEntityLocation = default;
        RawGroundCoordinates = _unset;
        ModifiedGroundCoordinates = _unset;

        _displayedMousePosition = Input.mousePosition;

        _outlines.Clear();

        OutlineManager.OutlineMode outlineMode = OutlineManager.OutlineMode.Green;

        Ray inputRay = _camera.ScreenPointToRay(Input.mousePosition);

        bool groundHit = MainSceneController.Shared.Raycast(inputRay, out var raycastResult);

        // Cap the raycast distance to the ground distance (or default distance if we don't hit the ground)
        float raycastDistance = groundHit
            ? Mathf.Max(raycastResult.DistanceToHit, raycastResult.DistanceToHitSeabed)
            : MaxRaycastDistance;

        HexCoordinates hexCoords =
            HexCoordinates.FromPosition(raycastResult.HitPoint, Dimensions.CurrentDimensionId);

        RawGroundCoordinates = hexCoords;

        bool raycastIntercepted = false;
        // Uncomment to see player raycast in the scene
        // Debug.DrawLine(inputRay.origin, inputRay.origin + inputRay.direction * raycastResult.DistanceToHitSeabed, Color.magenta);
        // Debug.DrawLine(inputRay.origin, inputRay.origin + inputRay.direction * raycastResult.DistanceToHit, Color.cyan);

        HoveredHitPoint = null;

        var entityHits = MainSceneController.Shared.RaycastEntitiesForPlayerAction(inputRay, _raycastLayer, raycastDistance);
        if (entityHits.Count > 0)
        {
            hexCoords = HexCoordinates.FromCollider(entityHits[0].hit.collider);
            groundHit = true;
            raycastIntercepted = true;
            HoveredHitPoint = entityHits[0].hit.point;
        }

        var coords = (SmallHexTile)hexCoords;

        ModifiedGroundCoordinates = hexCoords;

        // Update cursor based on highlighted entity type
        CursorType cursorType = _newCursorType;

        bool previousCombatMode = CombatMode;
        CombatMode = Input.GetKey(KeyCode.LeftControl) || Input.GetKeyDown(KeyCode.RightControl);

        // Update larger colliders while changing CombatMode
        if (CombatMode != previousCombatMode)
        {
            var enemies = MainSceneController.Shared.VisibleEntityManager.Enemies;
            foreach (var enemy in enemies.Values)
            {
                enemy.EnableAttackModeCollider(CombatMode);
            }
        }

        ulong lastHighlightedClaim = HighlightedClaim;
        HighlightedClaim = 0;

        for (int i = 0; i < 1; i++)
        {
            if (Player.Local.State.Incapacitated || /*BitCraftApp.Shared.IsShowingMap() ||*/ !groundHit ||
                RishInput.HasPointerOver() || MainSceneController.Shared.BuildMode)
            {
                cursorType = CursorType.Normal;
                break;
            }

            if (CombatMode)
            {
                cursorType = CursorType.Sword;
                break;
            }

            // For now the decision has been made to NOT change the cursor when holding the modifier to move
            // as it can be set as a modifier for a different action at the same time.
            /*
            if (IsMoveModifierDown())
            {
                cursorType = CursorType.HoldMove;
                break;
            }
            */

            CheckCliffHoverAndHighlight(raycastResult, raycastIntercepted, out bool cursorOnSideOfCliff,
                out bool canClimbCliff,
                _outlines, out outlineMode);

            if (cursorOnSideOfCliff)
            {
                cursorType = canClimbCliff ? CursorType.Climb : CursorType.Normal;
                break;
            }

            if (PlayerActionController.Shared.IsPaving || PlayerActionController.Shared.IsPillarShaping)
            {
                cursorType = CursorType.Building;
                break;
            }

            if (PlayerActionController.Shared.HoldMove)
            {
                cursorType = CursorType.HoldMove;
                break;
            }

            foreach (var candidate in entityHits)
            {
                _candidateOutlines.Clear();
                if (GetOutlineAndCursorForEntity(candidate.entity, out var candidateCursor, _candidateOutlines, out var candidateMode))
                {
                    _outlines.AddRange(_candidateOutlines);
                    cursorType = candidateCursor;
                    outlineMode = candidateMode;
                    HoveredEntityLocation = GetEntityLocation(candidate.entity);
                    HoveredHitPoint = candidate.hit.point;
                    HoveredEntityId = candidate.entity.EntityId;
                    break;
                }
            }

            if (HasHoveredEntity) break;

            if (GetOutlineAndCursorForCoords(coords, out cursorType, _outlines, out outlineMode, out var entityId))
            {
                HoveredEntityId = entityId;
                var coord = LocationState.Get(entityId);
                if (coord != null)
                {
                    HoveredEntityLocation = (FloatHexTile)coord.SmallHexTileCoordinates;
                }
                else
                {
                    HoveredEntityLocation = MobileEntityState.Get(entityId)?.Location ?? default;
                }
                break;
            }

            cursorType = CursorType.Normal;
            break;
        }

        if (lastHighlightedClaim != 0 && HighlightedClaim == 0)
        {
            BorderRenderer.DecrementBorderVisibilityCounter(lastHighlightedClaim);
        }
        else if (lastHighlightedClaim == 0 && HighlightedClaim != 0)
        {
            BorderRenderer.IncrementBorderVisibilityCounter(HighlightedClaim);
        }

        if (cursorType != _newCursorType)
        {
            _newCursorType = cursorType;
            DynamicCursor.Set(_newCursorType);
        }

        OutlineManager.SetOutline(outlineMode, _outlines);
    }

    private bool GetOutlineAndCursorForEntity(IEntity hitEntity, out CursorType cursorType, List<IOutline> newOutlineFocus, out OutlineManager.OutlineMode outlineMode)
    {
        var hitEntityId = hitEntity.EntityId;

        if (GetProjectSiteOutlineAndCursor(hitEntityId, out cursorType, newOutlineFocus, out outlineMode))
        {
            return true;
        }

        if (GetEnemyOutlineAndCursor(hitEntityId, out cursorType, newOutlineFocus, out outlineMode))
        {
            return true;
        }

        if (GetDroppedInventoryOutlineAndCursor(hitEntityId, out cursorType, newOutlineFocus, out outlineMode))
        {
            return true;
        }

        if (GetDeployableOutlineAndCursor(hitEntityId, out cursorType, newOutlineFocus, out outlineMode))
        {
            return true;
        }

        if (GetPlaceableOutlineAndCursor(hitEntityId, out cursorType, newOutlineFocus, out outlineMode))
        {
            return true;
        }

        if (GetNpcOutlineAndCursor(hitEntityId, out cursorType, newOutlineFocus, out outlineMode))
        {
            return true;
        }
        if (GetPlayerOutlineAndCursor(hitEntityId, out cursorType, newOutlineFocus, out outlineMode))
        {
            return true;
        }

        if (GetLootChestOutlineAndCursor(hitEntityId, out cursorType, newOutlineFocus, out outlineMode))
        {
            return true;
        }

        if (GetResourceOutlineAndCursor(hitEntityId, out cursorType, newOutlineFocus, out outlineMode))
        {
            return true;
        }

        if (GetWispOutlineAndCursor(hitEntity, out cursorType, newOutlineFocus, out outlineMode))
        {
            return true;
        }

        if (GetBuildingOutlineAndCursor(hitEntityId, out cursorType, newOutlineFocus, out outlineMode))
        {
            if (BuildingState.TryGet(hitEntityId, out var buildingState) &&
                LocationState.TryGet(buildingState.EntityId, out var buildingLocationState))
            {
                var buildingClaim = BuildingClaimDesc.Get(buildingState.BuildingDescriptionId);
                if (buildingClaim != null)
                {
                    HighlightedClaim = ClaimState.GetClaimDescOnTile(buildingLocationState.SmallHexTileCoordinates)?.EntityId ?? 0;
                }
            }

            return true;
        }

        return false;
    }

    private bool GetOutlineAndCursorForCoords(SmallHexTile coords, out CursorType cursorType,
        List<IOutline> newOutlineFocus, out OutlineManager.OutlineMode outlineMode, out ulong entityId)
    {
        // These outlines should follow the same action order found in PlayerActionController.GetActions
        if (GetEnemyOutlineAndCursor(coords, out cursorType, newOutlineFocus, out outlineMode, out entityId))
        {
            return true;
        }

        if (GetDroppedInventoryOutlineAndCursor(coords, out cursorType, newOutlineFocus, out outlineMode, out entityId))
        {
            return true;
        }

        if (GetDeployableOutlineAndCursor(coords, out cursorType, newOutlineFocus, out outlineMode, out entityId))
        {
            return true;
        }

        if (GetPlaceableOutlineAndCursor(coords, out cursorType, newOutlineFocus, out outlineMode, out entityId))
        {
            return true;
        }

        if (GetNpcOutlineAndCursor(coords, out cursorType, newOutlineFocus, out outlineMode, out entityId))
        {
            return true;
        }

        if (GetPlayerOutlineAndCursor(coords, out cursorType, newOutlineFocus, out outlineMode, out entityId))
        {
            return true;
        }

        if (GetLootChestOutlineAndCursor(coords, out cursorType, newOutlineFocus, out outlineMode, out entityId))
        {
            return true;
        }

        if (GetResourceOutlineAndCursor(coords, out cursorType, newOutlineFocus, out outlineMode, out entityId))
        {
            return true;
        }

        if (GetWispOutlineAndCursor(coords, out cursorType, newOutlineFocus, out outlineMode))
        {
            return true;
        }

        if (GetBuildingOutlineAndCursor(coords, out cursorType, newOutlineFocus, out outlineMode, out entityId))
        {
            var buildingState = BuildingState.Get(entityId);
            var buildingClaim = BuildingClaimDesc.Get(buildingState.BuildingDescriptionId);
            if (buildingClaim != null)
            {
                HighlightedClaim = ClaimState.GetClaimDescOnTile(coords)?.EntityId ?? 0;
            }

            return true;
        }

        SetLineRendererCenter(null);
        return false;
    }

    CursorType GetToolCursor(int toolId)
    {
        switch (ToolTypeDesc.Get(toolId).Name)
        {
            case "Axe": return CursorType.Axe;
            case "Pickaxe": return CursorType.Pickaxe;
            case "Shovel": return CursorType.Shovel;
            case "Knife": return CursorType.Knife;
            case "Scythe": return CursorType.Scythe;
            case "Fishing Rod": return CursorType.Fishing;
            default: return CursorType.Hand;
        }
    }

    void BuildExtractionTable()
    {
        if (_resourceCursors != null)
        {
            return;
        }

        _resourceCursors = new Dictionary<int, CursorType>();
        foreach (var resource in ResourceDesc.Enumerator)
        {
            var resourceId = resource.Id;
            var recipe = ExtractionRecipeDesc.Enumerator.FirstOrDefault(r => r.ResourceId == resourceId);
            CursorType cursor;
            if (recipe == null || recipe.ToolRequirements.Count == 0)
            {
                cursor = CursorType.Hand;
            }
            else
            {
                var toolId = recipe.ToolRequirements[0].ToolType;
                cursor = GetToolCursor(toolId);
            }

            _resourceCursors[resourceId] = cursor;
        }
    }

    private void CheckCliffHoverAndHighlight(HexRaycastResult raycastResult, bool raycastIntercepted,
        out bool cursorOnSideOfCliff,
        out bool canClimbCliff, List<IOutline> outlines, out OutlineManager.OutlineMode outlineMode)
    {

        outlineMode = OutlineManager.OutlineMode.Green;
        cursorOnSideOfCliff = raycastResult.SideHit.HasValue && !raycastIntercepted;
        var start = Player.Local.LocalFloatCoordinates;
        canClimbCliff = false;
        int indicator = -1;

        if (cursorOnSideOfCliff)
        {
            var targetedSide = raycastResult.SideHit.Value;
            var ability = new AbilityClimb(raycastResult.HitTile, targetedSide);

            if (ability.IsEnabled())
            {
                canClimbCliff = ability.Evaluate(out var _);

                if (ability.ElevationDelta > 0)
                {
                    indicator = (int)(canClimbCliff ? ClimbIndicator.IndicatorType.ClimbUp : ClimbIndicator.IndicatorType.NoClimbUp);
                }
                else if (ability.ElevationDelta < 0)
                {
                    indicator = (int)(canClimbCliff ? ClimbIndicator.IndicatorType.ClimbDown : ClimbIndicator.IndicatorType.NoClimbDown);
                }

                if (!canClimbCliff)
                {
                    if (ability.DestinationTiles.HasValue)
                    {
                        var blockedTile = ability.DestinationTiles.Value.Item1;
                        if (GetOutlineAndCursorForCoords(blockedTile, out _, outlines, out _, out _))
                        {
                            outlineMode = OutlineManager.OutlineMode.Red;
                        }
                    }
                }
            }
        }

        for (int i = 0; i < _cliffIndicators.Length; i++)
        {
            bool shouldBeActive = i == indicator;
            if (_cliffIndicators[i].gameObject.activeSelf != shouldBeActive)
            {
                _cliffIndicators[i].gameObject.SetActive(shouldBeActive);
            }

            if (shouldBeActive)
            {
                ClimbIndicator.SetIndicatorTransformForCliff(_cliffIndicators[i], (ClimbIndicator.IndicatorType)i,
                    raycastResult.HitTile, raycastResult.SideHit.Value);
            }
        }
    }

    public static bool GetLootChestOutlineAndCursor(SmallHexTile coords, out CursorType cursorType,
        List<IOutline> outlines, out OutlineManager.OutlineMode outlineMode, out ulong entityId)
    {
        var lootChestState = LootChestState.GetComponentAtLocation(coords);
        entityId = lootChestState?.EntityId ?? 0;
        return GetLootChestOutlineAndCursor(lootChestState, out cursorType, outlines, out outlineMode);
    }

    public static bool GetLootChestOutlineAndCursor(ulong entityId, out CursorType cursorType, List<IOutline> outlines,
        out OutlineManager.OutlineMode outlineMode)
    {
        var lootChestState = LootChestState.Get(entityId);
        return GetLootChestOutlineAndCursor(lootChestState, out cursorType, outlines, out outlineMode);
    }

    public static bool GetLootChestOutlineAndCursor(LootChestState lootChestState, out CursorType cursorType,
        List<IOutline> outlines, out OutlineManager.OutlineMode outlineMode)
    {

        outlineMode = OutlineManager.OutlineMode.Green;
        cursorType = CursorType.Building;
        if (lootChestState != null)
        {
            if (MainSceneController.Shared.VisibleEntityManager.LootChests.TryGetValue(lootChestState.EntityId,
                    out var lootChestFeature))
            {
                outlines.Add(lootChestFeature);
                return true;
            }
        }

        return false;
    }


    public static bool GetProjectSiteOutlineAndCursor(ulong entityId, out CursorType cursorType, List<IOutline> outlines, out OutlineManager.OutlineMode outlineMode)
    {
        cursorType = CursorType.Building;
        outlineMode = OutlineManager.OutlineMode.Green;
        if (!ProjectSiteState.TryGet(entityId, out var site))
        {
            return false;
        }

        if (ProjectSiteEntity.VisibleProjectSites.TryGetValue(entityId, out var outline))
            outlines.Add(outline);

        if (site.OwnerId == 0)
        {
            outlineMode = OutlineManager.OutlineMode.Orange;
        }
        else if (!ClaimState.CanInteractWithTile(GameState.Coordinates(entityId), ClaimPermission.Usage))
        {
            outlineMode = OutlineManager.OutlineMode.Red;
        }

        return true;
    }

    public static bool GetBuildingOutlineAndCursor(SmallHexTile coords, out CursorType cursorType, List<IOutline> outlines,
        out OutlineManager.OutlineMode outlineMode, out ulong entityId)
    {
        var buildingState = BuildingState.GetBuildingState(coords, true);
        if (buildingState == null && FloatingPlatformDesc.TryGetPlatformAt(coords, out var platform))
        {
            //Floating platforms have no hitbox tiles: hovering any tile of the deck selects the platform
            buildingState = platform;
        }
        entityId = buildingState?.EntityId ?? 0;
        return GetBuildingOutlineAndCursor(buildingState, out cursorType, outlines, out outlineMode);
    }

    public static bool GetBuildingOutlineAndCursor(ulong entityId, out CursorType cursorType, List<IOutline> outlines,
        out OutlineManager.OutlineMode outlineMode)
    {
        var buildingState = BuildingState.Get(entityId);
        return GetBuildingOutlineAndCursor(buildingState, out cursorType, outlines, out outlineMode);
    }

    public static bool GetBuildingOutlineAndCursor(BuildingState buildingState, out CursorType cursorType,
        List<IOutline> outlines, out OutlineManager.OutlineMode outlineMode)
    {

        outlineMode = OutlineManager.OutlineMode.Green;
        cursorType = CursorType.Building;

        if (buildingState != null && buildingState.Description.InteractPermission !=
            BuildingInteractionLevel.None)
        {
            if (MainSceneController.Shared.VisibleEntityManager.Buildings.TryGetValue(buildingState.EntityId,
                    out var buildingFeature))
            {
                var location = SmallHexTile.FromPosition(buildingFeature.GetRootPosition(), Dimensions.OVERWORLD);
                outlines.Add(buildingFeature);

                ulong buildingOwner = buildingState.ClaimEntityId;
                if (buildingOwner == 0)
                {
                    outlineMode = OutlineManager.OutlineMode.Orange;
                }
                else if (buildingState.IsPortalToWhiteListedInteriorOrOverworld() ||
                    buildingState.Description.HasCategory(BuildingCategory.Crafting) ||
                    ClaimState.CanInteractWithBuilding(
                             buildingState,
                             ClaimPermission.Usage))
                {
                    outlineMode = OutlineManager.OutlineMode.Green;
                }
                else
                {
                    outlineMode = OutlineManager.OutlineMode.Red;
                }

                if (outlineMode == OutlineManager.OutlineMode.Green && buildingState.Description.HasCategory(BuildingCategory.Crafting))
                {
                    SetLineRendererCenter(location);
                    outlines.AddRange(GetNearbyDeployables(buildingState.Footprint(location)));
                }
            }

            if (PortalState.TryGet(buildingState.EntityId, out var portal))
            {
                cursorType = CursorType.Enter;
                if (!portal.Enabled)
                {
                    outlineMode = OutlineManager.OutlineMode.Red;
                }
            }

            return true;
        }

        return false;
    }

    public static bool GetPlaceableOutlineAndCursor(SmallHexTile coords, out CursorType cursorType, List<IOutline> outlines,
        out OutlineManager.OutlineMode outlineMode, out ulong entityId)
    {
        if (!PlaceableState.TryGetAtLocation(coords, out var placeableState))
        {
            entityId = 0;
            outlineMode = OutlineManager.OutlineMode.Green;
            cursorType = CursorType.Hand;
            return false;
        }

        entityId = placeableState.EntityId;
        return GetPlaceableOutlineAndCursor(placeableState, out cursorType, outlines, out outlineMode);
    }

    public static bool GetPlaceableOutlineAndCursor(ulong entityId, out CursorType cursorType, List<IOutline> outlines,
        out OutlineManager.OutlineMode outlineMode)
    {
        return GetPlaceableOutlineAndCursor(PlaceableState.Get(entityId), out cursorType, outlines, out outlineMode);
    }

    public static bool GetPlaceableOutlineAndCursor(PlaceableState placeableState, out CursorType cursorType,
        List<IOutline> outlines, out OutlineManager.OutlineMode outlineMode)
    {
        outlineMode = OutlineManager.OutlineMode.Green;
        cursorType = CursorType.Hand;

        if (placeableState == null)
        {
            return false;
        }

        if (MainSceneController.Shared.VisibleEntityManager.Placeables.TryGetValue(placeableState.EntityId, out var feature))
        {
            outlines.Add(feature);
            return true;
        }

        return false;
    }

    public static bool GetEnemyOutlineAndCursor(SmallHexTile coords, out CursorType cursorType, List<IOutline> outlines,
        out OutlineManager.OutlineMode outlineMode, out ulong entityId)
    {
        entityId = 0;

        // Scan for enemies at the coordinates
        var enemyEntity = MainSceneController.Shared.VisibleEntityManager.Enemies.Values.FirstOrDefault(e =>
            GameState.CoordinatesFloat(e.EntityId).ParentSmallTile == coords);

        if (enemyEntity != null)
        {
            entityId = enemyEntity.EntityId;
            return GetEnemyOutlineAndCursor(enemyEntity.EntityId, out cursorType, outlines, out outlineMode);
        }


        outlineMode = OutlineManager.OutlineMode.Red;
        cursorType = CursorType.Sword;

        return false;
    }

    public static bool GetEnemyOutlineAndCursor(ulong entityId, out CursorType cursorType, List<IOutline> outlines,
        out OutlineManager.OutlineMode outlineMode)
    {

        outlineMode = OutlineManager.OutlineMode.Red;
        cursorType = CursorType.Sword;

        if (!MainSceneController.Shared.VisibleEntityManager.Enemies.TryGetValue(entityId, out var enemy)) return false;

        const int huntingSkillId = 9; // We should really get this from static data instead
        var toolTypeDesc = SpacetimeService.conn.Db.ToolTypeDesc.SkillId.Find(huntingSkillId);

        if (RecipeUtils.MeetsToolRequirement(toolTypeDesc.Id, enemy.Tier, Player.Local.State))
        {
            outlineMode = OutlineManager.OutlineMode.Green;
        }

        outlines.Add(enemy);
        return true;
    }

    public static bool GetPlayerOutlineAndCursor(SmallHexTile coords, out CursorType cursorType, List<IOutline> outlines,
        out OutlineManager.OutlineMode outlineMode, out ulong entityId)
    {
        entityId = 0;

        // Scan for players at the coordinates
        var playerEntity = MainSceneController.Shared.VisibleEntityManager.Players.Values.FirstOrDefault(e =>
            GameState.CoordinatesFloat(e.EntityId).ParentSmallTile == coords && !Player.IsLocal(e.EntityId));
        if (playerEntity != null)
        {
            entityId = playerEntity.EntityId;
            return GetPlayerOutlineAndCursor(playerEntity.EntityId, out cursorType, outlines, out outlineMode);
        }


        outlineMode = OutlineManager.OutlineMode.Green;
        cursorType = CursorType.Normal;

        return false;
    }

    public static bool GetPlayerOutlineAndCursor(ulong entityId, out CursorType cursorType,
        List<IOutline> outlines, out OutlineManager.OutlineMode outlineMode)
    {

        outlineMode = OutlineManager.OutlineMode.Green;
        cursorType = CursorType.Normal;

        if (MainSceneController.Shared.VisibleEntityManager.Players.TryGetValue(entityId,
                out var player))
        {
            outlines.Add(player);
            return true;
        }

        return false;
    }

    public static bool GetNpcOutlineAndCursor(SmallHexTile coords, out CursorType cursorType, List<IOutline> outlines,
        out OutlineManager.OutlineMode outlineMode, out ulong entityId)
    {
        entityId = 0;
        // Scan for NPS's at the coordinates
        var npcEntity = MainSceneController.Shared.VisibleEntityManager.Npcs.Values.FirstOrDefault(e =>
            GameState.CoordinatesFloat(e.EntityId).ParentSmallTile == coords);
        if (npcEntity != null)
        {
            entityId = npcEntity.EntityId;
            return GetNpcOutlineAndCursor(npcEntity.EntityId, out cursorType, outlines, out outlineMode);
        }


        outlineMode = OutlineManager.OutlineMode.Blue;
        cursorType = Player.Local.State.CanChat() ? CursorType.Speech : CursorType.Normal;

        return false;
    }

    public static bool GetNpcOutlineAndCursor(ulong entityId, out CursorType cursorType, List<IOutline> outlines,
        out OutlineManager.OutlineMode outlineMode)
    {

        outlineMode = OutlineManager.OutlineMode.Blue;
        cursorType = Player.Local.State.CanChat() ? CursorType.Speech : CursorType.Normal;

        if (MainSceneController.Shared.VisibleEntityManager.Npcs.TryGetValue(entityId, out var npc))
        {
            outlines.Add(npc);
            return true;
        }

        return false;
    }

    public static bool GetResourceOutlineAndCursor(SmallHexTile coords, out CursorType cursorType, List<IOutline> outlines,
        out OutlineManager.OutlineMode outlineMode, out ulong entityId)
    {
        entityId = 0;
        if (ResourceState.TryGetComponentAtLocation(coords, out var deposit))
        {
            entityId = deposit.EntityId;
        }

        return GetResourceOutlineAndCursor(entityId, out cursorType, outlines, out outlineMode);
    }

    public static bool GetResourceOutlineAndCursor(ulong entityId, out CursorType cursorType, List<IOutline> outlines,
        out OutlineManager.OutlineMode outlineMode)
    {
        var resourceState = ResourceState.Get(entityId);
        return GetResourceOutlineAndCursor(resourceState, out cursorType, outlines, out outlineMode);
    }

    public static bool GetResourceOutlineAndCursor(ResourceState deposit, out CursorType cursorType,
        List<IOutline> outlines, out OutlineManager.OutlineMode outlineMode)
    {
        outlineMode = OutlineManager.OutlineMode.Green;
        cursorType = CursorType.Normal;

        if (deposit == null)
        {
            return false;
        }

        var extractAbility = new AbilityExtract(deposit.EntityId);
        if (!extractAbility.IsEnabled())
        {
            return false;
        }

        var coords = LocationState.Get(deposit.EntityId).SmallHexTileCoordinates;
        if (MainSceneController.Shared.VisibleEntityManager.Resources.TryGetValue(coords, out var feature))
        {
            if (_resourceCursors != null)
            {
                _resourceCursors.TryGetValue(deposit.ResourceId, out cursorType);
            }

            var location = SmallHexTile.FromPosition(feature.GetRootPosition(), Dimensions.CurrentDimensionId);
            outlines.Add(feature);

            if (!extractAbility.Evaluate(out var _))
            {
                outlineMode = OutlineManager.OutlineMode.Red;
            }

            // Success, highlight deployable as well
            SetLineRendererCenter(location);
            outlines.AddRange(GetNearbyDeployables(deposit.Footprint(location)));
            return true;
        }
        return false;
    }

    public static bool GetWispOutlineAndCursor(IEntity entity, out CursorType cursorType, List<IOutline> outlines,
        out OutlineManager.OutlineMode outlineMode)
    {
        outlineMode = OutlineManager.OutlineMode.Blue;
        cursorType = Player.Local.State.CanExtract() ? CursorType.Normal : CursorType.Speech;
        if (BitCraft.Onboarding.Companion.Active &&

            //no entity id, compare ref
            Equals(BitCraft.Onboarding.Companion.Transform.GetComponent<IEntity>(), entity))
        {
            return true;
        }

        return false;
    }

    public static bool GetWispOutlineAndCursor(SmallHexTile coords, out CursorType cursorType, List<IOutline> outlines,
        out OutlineManager.OutlineMode outlineMode)
    {

        outlineMode = OutlineManager.OutlineMode.Blue;
        cursorType = Player.Local.State.CanExtract() ? CursorType.Normal : CursorType.Speech;
        if (BitCraft.Onboarding.Companion.GetTargetCoordinates(out var companionCoord) &&
            companionCoord == coords)
        {
            return true;
        }

        return false;
    }


    public static bool GetDroppedInventoryOutlineAndCursor(SmallHexTile coords, out CursorType cursorType, List<IOutline> outlines,
        out OutlineManager.OutlineMode outlineMode, out ulong entityId)
    {
        entityId = 0;
        var droppedInventory = MainSceneController.Shared.VisibleEntityManager.DroppedInventoriesOn(coords).FirstOrDefault();
        if (droppedInventory != null)
        {
            entityId = droppedInventory.EntityId;
            return GetDroppedInventoryOutlineAndCursor(droppedInventory, out cursorType, outlines, out outlineMode);
        }
        outlineMode = OutlineManager.OutlineMode.Red;
        cursorType = CursorType.Hand;
        return false;
    }

    public static bool GetDroppedInventoryOutlineAndCursor(ulong entityId, out CursorType cursorType, List<IOutline> outlines,
        out OutlineManager.OutlineMode outlineMode)
    {
        MainSceneController.Shared.VisibleEntityManager.DroppedInventories.TryGetValue(entityId, out var droppedInventory);
        return GetDroppedInventoryOutlineAndCursor(droppedInventory, out cursorType, outlines, out outlineMode);
    }

    public static bool GetDroppedInventoryOutlineAndCursor(DroppedInventoryEntity droppedInventory, out CursorType cursorType,
        List<IOutline> outlines, out OutlineManager.OutlineMode outlineMode)
    {

        outlineMode = OutlineManager.OutlineMode.Red;
        cursorType = CursorType.Hand;

        if (droppedInventory != null && droppedInventory.CanInteractWith() && Player.Local.State.CanDoAdvancedActions())
        {
            var droppedInventoryLocation = LocationState.Get(droppedInventory.EntityId).SmallHexTileCoordinates;
            outlineMode = DetermineOutlineMode();
            OutlineManager.OutlineMode DetermineOutlineMode()
            {
                if (droppedInventory.IsOwner())
                {
                    return OutlineManager.OutlineMode.Green;
                }
                return droppedInventory.CanInteractWith() ? OutlineManager.OutlineMode.Orange : OutlineManager.OutlineMode.Red;
            }

            outlines.Add(droppedInventory);
            return true;
        }

        return false;
    }

    public static bool GetDeployableOutlineAndCursor(SmallHexTile coords, out CursorType cursorType, List<IOutline> outlines,
        out OutlineManager.OutlineMode outlineMode, out ulong entityId)
    {
        var deployable = MainSceneController.Shared.VisibleEntityManager.DeployableOn(coords);
        entityId = deployable?.EntityId ?? 0;
        return GetDeployableOutlineAndCursor(deployable, out cursorType, outlines, out outlineMode);
    }

    public static bool GetDeployableOutlineAndCursor(ulong entityId, out CursorType cursorType, List<IOutline> outlines,
        out OutlineManager.OutlineMode outlineMode)
    {
        MainSceneController.Shared.VisibleEntityManager.Deployables.TryGetValue(entityId, out var deployable);
        return GetDeployableOutlineAndCursor(deployable, out cursorType, outlines, out outlineMode);
    }

    public static bool GetDeployableOutlineAndCursor(DeployableEntity deployable, out CursorType cursorType,
        List<IOutline> outlines, out OutlineManager.OutlineMode outlineMode)
    {

        outlineMode = OutlineManager.OutlineMode.Red;
        cursorType = CursorType.Hand;

        if (deployable != null)
        {
            if (deployable.Description.Name == "Siege Engine" && BitCraft.Global.EmpireSiegeEngineState.TryGet(deployable.EntityId, out var se) &&
                BitCraft.Global.EmpireNodeSiegeState.TryGetActiveAttackerSiege(se.BuildingEntityId, out var att) && att.EmpireEntityId == Player.Local.EmpireEntityId)
            {
                outlineMode = OutlineManager.OutlineMode.Green;
            }
            else
            {
                if (deployable.State.OwnerId == Player.LocalEntityId || deployable.Description.Barter > 0)
                {
                    outlineMode = OutlineManager.OutlineMode.Green;
                }
                else
                {
                    var passengersInVehicle = deployable.PassengerCount;
                    var passengerCapacity = deployable.Description.Capacity - 1;
                    if (passengersInVehicle < passengerCapacity)
                    {
                        outlineMode = OutlineManager.OutlineMode.Orange; //We can board vehicle as a passenger
                    }
                    else if (MountingState.TryGet(Player.LocalEntityId, out var ms) && ms.DeployableEntityId == deployable.EntityId)
                    {
                        outlineMode = OutlineManager.OutlineMode.Orange; //We're a passenger and can disembark
                    }
                }
            }
            outlines.Add(deployable);
            return true;
        }

        return false;
    }

    private static IEnumerable<IOutline> GetNearbyDeployables(List<(SmallHexTile, FootprintType)> footprint)
    {
        var maxDistance = ParametersDesc.Values.DepositToDeployablesRange;

        foreach (var deployable in SpacetimeService.conn.Db.DeployableStateV2.OwnerId.Filter(Player.LocalEntityId))
        {
            if (MobileEntityState.TryGet(deployable.EntityId, out var mobileEntityState) &&
                mobileEntityState.Location.ParentSmallTile.DistanceTo(footprint) <= maxDistance &&
                MainSceneController.Shared.VisibleEntityManager.Deployables.TryGetValue(deployable.EntityId, out var deployableEntity))
            {
                yield return deployableEntity;
            }
        }
    }

    private static void SetLineRendererCenter(SmallHexTile? center)
    {
        if (!center.HasValue)
        {
            _lineRendererCenter = default;
            Shared._lineRenderer.positionCount = 0;
            return;
        }

        if (!UserPrefs.ShowDeployableRangeRadius || _lineRendererCenter == center.Value)
        {
            return;
        }

        LineRendererPositions.Clear();
        var radius = ParametersDesc.Values.DepositToDeployablesRange;

        foreach (var hexDirection in HexDirectionExtensions.Flat)
        {
            var directionOfFill = hexDirection.NextFlat().NextFlat();
            var cornerIndex = (int)hexDirection / 2;
            var corner1 = HexMetrics.SmallHexTileCorners[cornerIndex];
            var corner2 = HexMetrics.SmallHexTileCorners[cornerIndex + 1];

            //First add the corner X steps away
            var neighbor = center.Value.Neighbor(hexDirection, radius);
            var (elevation, waterLevel) = TerrainChunks.GetElevationAndWaterLevelShort(neighbor.ParentLargeTile);
            var height = Mathf.Max(elevation, waterLevel) + Mathf.Epsilon;
            LineRendererPositions.Add(neighbor.ToCenterPosition(height) + corner1);
            LineRendererPositions.Add(neighbor.ToCenterPosition(height) + corner2);

            //Then add X tiles until we reach the next corner
            for (var j = 0; j < radius; j++)
            {
                neighbor = neighbor.Neighbor(directionOfFill);
                (elevation, waterLevel) = TerrainChunks.GetElevationAndWaterLevelShort(neighbor.ParentLargeTile);
                height = Mathf.Max(elevation, waterLevel) + Mathf.Epsilon;
                LineRendererPositions.Add(neighbor.ToCenterPosition(height) + corner1);
                LineRendererPositions.Add(neighbor.ToCenterPosition(height) + corner2);
            }
        }

        Shared._lineRenderer.positionCount = LineRendererPositions.Count;
        Shared._lineRenderer.SetPositions(LineRendererPositions.ToArray());
        _lineRendererCenter = center.Value;
    }

    private static void WorldspaceTooltipInput_OnActiveChanged(bool isActive)
    {
        Shared._lineRenderer.enabled = isActive;
    }

    private static FloatHexTile GetEntityLocation(IEntity entity)
    {
        if (LocationState.TryGet(entity.EntityId, out var locationState))
        {
            return (FloatHexTile)locationState.SmallHexTileCoordinates;
        }

        if (MobileEntityState.TryGet(entity.EntityId, out var mobileEntityState))
        {
            return mobileEntityState.Location;
        }

        var entityTransform = ((Component)entity).transform;
        return FloatHexTile.FromPosition(entityTransform.position, Dimensions.CurrentDimensionId);
    }

    // For now the decision has been made to NOT change the cursor when holding the modifier to move
    // as it can be set as a modifier for a different action at the same time.
    /*
    private bool IsMoveModifierDown()
    {
        var modifier = HotkeysActions.BasicControls.Move.controls.FirstOrDefault(x => x.usages.Any(y => y == "Modifier"));
        return modifier?.IsPressed() ?? false;
    }
    */

    private void OnPopupOpen(PopupType popupType)
    {
        if (popupType != PopupType.WorldContextMenu)
        {
            return;
        }
        _freezeHoverData = true;
    }

    private void OnContextMenu(bool open)
    {
        if (!open)
        {
            _freezeHoverData = false;
        }
    }

    public void Enable()
    {
        enabled = true;
    }

    public void Disable()
    {
        _outlines.Clear();
        OutlineManager.SetOutline(OutlineManager.OutlineMode.Green, _outlines);
        enabled = false;
    }
}