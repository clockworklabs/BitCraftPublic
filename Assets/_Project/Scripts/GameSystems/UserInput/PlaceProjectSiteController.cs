using System;
using System.Collections;
using BitCraft.GameSystems.AssetManagement;
using UnityEngine;
using BitCraft.Spacetime;
using BitCraft;
using BitCraft.UI.Randy;

internal enum BuildControllerStep
{
    ModulePosition,
    ModuleDirection
}

public interface IBuildUIController
{
    event Action OnBuildCancel;
    event Action OnBuildComplete;
}

public class PlaceProjectSiteController : MonoBehaviour
{
    [SerializeField]
    private Material invisibleMaterial;

    const ulong CLAIM_PREVIEW_ID = 1;
    public static PlaceProjectSiteController Instance { get; private set; }
    public static IPseudoEntity CurrentPseudoEntity { get; private set; }

    public event Action OnPlanningStarted;

    public event Action OnBuildPositionChanging;

    public event Action OnBuildPositionChanged;

    public delegate void PlanningEndingEventHandler(bool hasBeenBuilt);

    public event PlanningEndingEventHandler OnPlanningEnding;
    public Material StaticBlueprintMat { get; private set; }
    public Feature Feature => _curModel;

    private BuildingClaimDesc _claim;
    public SmallHexTile _buildPosition { get; private set; }
    private HexDirection _direction;

    private BuildingState _existingBuilding;
    private ResourceState _existingResource;

    private Feature _curModel;

    private const ulong PROPOSED_ENTITY_ID = 0xffff_fff9;

    private bool _inputIsRegistered;
    private bool _hasBorderVisibilityOverride;

    private void Awake()
    {
        Instance = this;
        AddressableAssetsManager.LoadMaterial("StaticBlueprintMat", mat => StaticBlueprintMat = mat);
    }

    public void Init(BuildingDesc building, HexCoordinates center, ulong existingBuildingEntityId = 0, ConstructionRecipeDesc constructionRecipe = null)
    {
        _claim = BuildingClaimDesc.Get(building.Id);
        _direction = HexDirection.Ne;
        _buildPosition = (SmallHexTile)center;
        if (existingBuildingEntityId != 0 && BuildingState.TryGet(existingBuildingEntityId, out _existingBuilding))
        {
            _direction = _existingBuilding.Direction;
            _buildPosition = GameState.Coordinates(existingBuildingEntityId);
        }

        var buildingState = new BuildingState
        {
            BuildingDescriptionId = building.Id,
            DirectionIndex = (int)_direction
        };

        CurrentPseudoEntity = new PseudoBuilding()
        {
            BuildingEntityId = PROPOSED_ENTITY_ID,
            MovedBuildingEntityId = existingBuildingEntityId,
            State = buildingState,
            Location = _buildPosition,
            Recipe = constructionRecipe,
        };

        InitCommon();
    }

    public void Init(ResourceDesc resource, HexCoordinates center, ulong existingResourceEntityId = 0, ResourcePlacementRecipeDesc resourcePlacementRecipe = null)
    {
        _claim = null;
        _direction = HexDirection.Ne;
        _buildPosition = (SmallHexTile)center;
        if (existingResourceEntityId != 0 && ResourceState.TryGet(existingResourceEntityId, out _existingResource))
        {
            _direction = _existingBuilding.Direction;
            _buildPosition = GameState.Coordinates(existingResourceEntityId);
        }

        var resourceDeposit = new ResourceState
        {
            ResourceId = resource.Id,
            DirectionIndex = (int)_direction
        };

        CurrentPseudoEntity = new PseudoResource()
        {
            ResourceEntityId = PROPOSED_ENTITY_ID,
            MovedResourceEntityId = existingResourceEntityId,
            State = resourceDeposit,
            Location = _buildPosition,
            Recipe = resourcePlacementRecipe
        };

        InitCommon();
    }

    public void Init(DeployableDesc deployable, HexCoordinates center, Vector2Int minMaxRange, Action<SmallHexTile, HexDirection, int> OnCompleteAction)
    {
        _claim = null;
        _direction = HexDirection.Ne;
        _buildPosition = (SmallHexTile)center;

        CurrentPseudoEntity = new PseudoDeployable()
        {
            DeployableEntityId = PROPOSED_ENTITY_ID,
            Location = _buildPosition,
            Desc = deployable,
            OnCompleteAction = OnCompleteAction,
            MinMaxRange = minMaxRange,
            Center = _buildPosition,
        };

        InitCommon();
    }

    public void Init(PlaceablePlacementDesc placeablePlacementDesc, HexCoordinates center, Action<SmallHexTile, HexDirection> onCompleteAction)
    {
        _claim = null;
        _direction = HexDirection.Ne;
        _buildPosition = (SmallHexTile)center;

        CurrentPseudoEntity = new PseudoPlaceable()
        {
            PlaceableEntityId = PROPOSED_ENTITY_ID,
            Location = _buildPosition,
            Recipe = placeablePlacementDesc,
            OnCompleteAction = onCompleteAction,
        };

        InitCommon();
    }

    private void InitCommon()
    {
        SetLocation(_buildPosition, _direction);
        StartCoroutine(WaitForConstructionMaterial());

        SetBorderVisibilityOverride(true);

        UpdateClaimPreview();

        ResumeInput();

        OnPlanningStarted?.Invoke();
    }

    public void EndInput()
    {
        if (_inputIsRegistered)
        {
            _inputIsRegistered = false;
            GameInputManager.Shared.Unregister(HandleInput);
        }
    }

    public void ResumeInput()
    {
        if (!_inputIsRegistered)
        {
            _inputIsRegistered = true;
            GameInputManager.Shared.Register(HandleInput, 10);
        }
    }


    private IEnumerator WaitForConstructionMaterial()
    {
        while (StaticBlueprintMat == null)
        {
            yield return null;
        }

        CurrentPseudoEntity.CreateFeature(_buildPosition, (f) =>
        {
            _curModel = f;
            foreach (var disabler in _curModel.Model.GetComponentsInChildren<DisableForPseudoEntities>())
            {
                disabler.gameObject.SetActive(false);
            }
            foreach (var renderer in _curModel.Model.GetComponentsInChildren<MeshRenderer>())
            {
                var mats = new Material[renderer.sharedMaterials.Length];
                for (var x = 0; x < mats.Length; x++)
                {
                    var sharedMat = renderer.sharedMaterials[x];

                    // The blueprint material should not affect fire
                    if (sharedMat != null && (sharedMat.name == "fire_basic"
                                              || sharedMat.name == "DirtDecal"))
                    {
                        mats[x] = invisibleMaterial;
                        continue;
                    }

                    // Skip hex marker display objects
                    if (sharedMat != null && sharedMat.name.StartsWith("HexMarker"))
                    {
                        continue;
                    }

                    mats[x] = StaticBlueprintMat;
                }

                renderer.sharedMaterials = mats;
            }

            foreach (var c in _curModel.Model.GetComponentsInChildren<Collider>())
            {
                c.enabled = false;
            }
        });
    }

    public string IsValidPlacement(out bool destroyResourcesWarning)
    {
        return CurrentPseudoEntity.IsValidPlacement(_buildPosition, CurrentPseudoEntity.GetFootprint(_buildPosition), out destroyResourcesWarning);
    }

    public bool IsValidEntrance()
    {
        return true;
    }

    public string IsValidClaim()
    {
        if (_claim != null && ClaimTileState.DoesHaveClaimsInRadius(_buildPosition,
                _claim.Radius + ParametersDesc.Values.MinDistanceBetweenClaims,
                _claim.Radius + ParametersDesc.Values.MinDistanceToNeutralClaims))
        {
            return "Cannot build too close to another claim";
        }

        return null;
    }

    public string IsValidDimension()
    {
        if (CurrentPseudoEntity == null || CurrentPseudoEntity.RequiredInteriorTier() == 0)
        {
            return null;
        }

        var requiredInteriorTier = CurrentPseudoEntity.RequiredInteriorTier();

        var curDimension = Dimensions.CurrentDimension;
        if (requiredInteriorTier == -1)
        {
            if (curDimension.InteriorInstanceId != 0)
            {
                return "This building can only be built in Overworld";
            }

            return null;
        }

        if (curDimension.DimensionType == DimensionType.AncientRuin || curDimension.DimensionType == DimensionType.Dungeon)
        {
            return "Can't build inside Ancient Ruins";
        }

        if (curDimension.InteriorInstanceId == 0)
        {
            return $"This building required Tier {requiredInteriorTier} interior";
        }

        var interior = InteriorInstanceDesc.Get(curDimension.InteriorInstanceId);
        if (interior.Tier < requiredInteriorTier)
        {
            return $"This building required Tier {requiredInteriorTier} interior";
        }

        return null;
    }

    public (SmallHexTile, HexDirection) Build()
    {
        if (!ConstructionController.Chaining)
        {
            OnPlanningEnded(true);
        }

        return (_buildPosition, _direction);
    }

    public (SmallHexTile, HexDirection) Placement()
    {
        return (_buildPosition, _direction);
    }


    public void Cancel()
    {
        OnPlanningEnded(false);
    }

    private void OnPlanningEnded(bool isSuccessful)
    {
        SetBorderVisibilityOverride(false);

        if (_curModel == null)
        {
            return;
        }

        OnPlanningEnding?.Invoke(isSuccessful);
        _curModel.HideHealthbar();
        _curModel.DestroyFeature(true);
        _curModel = null;

        BorderRenderer.RemoveBorder(CLAIM_PREVIEW_ID);

        FootprintRenderer.RemoveFootprint(PROPOSED_ENTITY_ID);
        CurrentPseudoEntity = null;
    }

    private void SetBorderVisibilityOverride(bool visible)
    {
        if (_hasBorderVisibilityOverride == visible)
        {
            return;
        }

        _hasBorderVisibilityOverride = visible;
        if (visible)
        {
            BorderRenderer.IncrementAllBordersVisibilityCounter();
        }
        else
        {
            BorderRenderer.DecrementAllBordersVisibilityCounter();
        }
    }

    public void SetLocation(SmallHexTile target, HexDirection direction)
    {
        if (target.DistanceTo(Player.Local.SmallHexTileCoordinates) > ParametersDesc.Values.MaxBuildRange)
        {
            return;
        }

        if (CurrentPseudoEntity.SnapToLargeTile && !target.IsCenter())
        {
            target = target.ToLargeTileCenter();
        }

        bool positionChanged = _buildPosition != target || direction != _direction;

        if (_curModel == null)
        {
            return;
        }

        var elevation = CurrentPseudoEntity is PseudoBuilding { IsFloatingPlatform: true } pseudoBuilding
            ? FloatingPlatformDesc.PlacementElevation(target)
            : CurrentPseudoEntity.UseWaterLevel ? (TerrainChunkState.GetSurfaceElevation(target) ?? 0f) : TerrainChunks.GetElevation(target);
        _curModel.Model.transform.position = target.ToCenterPosition(elevation);

        _curModel.Canvas.gameObject.SetActive(false);

        int footprintLayer = LayerMask.NameToLayer("Footprint");
        var models = _curModel.Model.GetComponentsInChildren<MeshRenderer>();
        foreach (var model in models)
        {
            model.gameObject.layer = footprintLayer;
        }

        if (positionChanged)
        {
            OnBuildPositionChanging?.Invoke();
            _direction = direction;
            _buildPosition = target;
            CurrentPseudoEntity.SetDirection(direction);
            CurrentPseudoEntity.Location = _buildPosition;
            var allowPartiallySubmerged = CurrentPseudoEntity.BuildingState?.Description.FulfillsFunction(BuildingCategory.TerrraformingBase, 1) ?? false;
            FootprintRenderer.AddPseudoFootprint(CurrentPseudoEntity, allowPartiallySubmerged);
            UpdateClaimPreview();
            OnBuildPositionChanged?.Invoke();
        }
    }

    private void OnRotate(int steps)
    {
        if (steps == 0)
        {
            return;
        }

        var direction = _direction;
        for (var i = 0; i < steps; i++)
        {
            direction = direction.PreviousFlat();
        }

        for (var i = 0; i > steps; i--)
        {
            direction = direction.NextFlat();
        }

        _curModel.Model.transform.forward = direction.Forward();
        SetLocation(_buildPosition, direction);
    }

    private void UpdateClaimPreview()
    {
        if (_claim == null)
        {
            return;
        }

        BorderRenderer.RemoveBorder(CLAIM_PREVIEW_ID);
        BorderRenderer.BorderAddTiles(CLAIM_PREVIEW_ID, SmallHexTile.CoordinatesInRadius(_buildPosition, _claim.Radius));
        BorderRenderer.BorderAddTile(CLAIM_PREVIEW_ID, _buildPosition);
        BorderRenderer.SetBorderTypeGetter(CLAIM_PREVIEW_ID, () => BorderRenderer.BorderType.ClaimPlacementPreview);
    }

    private bool HandleInput()
    {

        if (MouseHover.Shared.GetBuildingGroundCoordinates(out var coord))
        {
            SetLocation((SmallHexTile)coord, _direction);
        }


        if (Input.GetMouseButtonDown(0))
        {
            bool endInput = ConstructionController.BuildingWasCompleted();

            if (endInput)
            {
                EndInput();
            }
            return true;
        }

        if (Input.GetKeyDown(KeyCode.Q))
        {
            OnRotate(CurrentPseudoEntity.RotationSteps);
            return true;
        }

        if (Input.GetKeyDown(KeyCode.E))
        {
            OnRotate(-CurrentPseudoEntity.RotationSteps);
            return true;
        }

        if (Input.GetKeyDown(KeyCode.F))
        {
            ConstructionController.ExitConstructionMode();
            return true;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            ConstructionController.ExitConstructionMode();
            return true;
        }

        return false;
    }
}
