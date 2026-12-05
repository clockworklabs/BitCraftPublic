using System;
using System.Collections;
using BitCraft;
using BitCraft.UI;
using UnityEngine;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using UnityEngine.InputSystem;

public partial class PlayerActionController : MonoBehaviour
{
    public static PlayerActionController Shared { get; private set; }

    // Mouse Gestures
    private MoveInteractRecognizer _moveInteract;
    private TargetRecognizer _target;
    private MoveRecognizer _move;
    private SecondaryClickRecognizer _secondaryClick;

    private FloatHexTile? _selected;
    private FloatHexTile? _selecting;
    private Feature selectedFeature;

    [SerializeField]
    private ClickIndicator _clickIndicatorPrefab;

    private ClickIndicator _clickIndicator;
    private bool _hideClickIndicator;

    [SerializeField]
    private GameObject _rightClickIndicatorPrefab;

    private GameObject _rightClickIndicator;

    [SerializeField]
    private ClickIndicator _waterClickIndicatorPrefab;

    private ClickIndicator _waterClickIndicator;

    private int _collidersLayerMask;
    private int _moveCollidersLayerMask;
    private bool _ignoreHold;
    private bool _ignoreInputUntilMouseUp;

    private Vector3 _positionOfLastTrigger;
    private float _lastMoveTimestamp;

    private const float MaxRaycastDistance = UserPrefs.MaxRenderDistance * HexMetrics.TerrainOuterRadius * 2;

    private Camera _camera;
    private CameraController _cameraController;

    [SerializeField]
    private bool _recordReplay = true;

    [SerializeField]
    private float _predictiveMovementMaxDistance = 25f;


    private bool Enabled => enabled && Player.Local != null && Player.Local.State != null && !Player.Local.State.Incapacitated;

    public event Action<FloatHexTile> OnGroundClick;

    public bool HandlingInput { get; set; } = true;
    public bool ActionsAllowed { get; set; } = true;
    public bool HoldMove { get; set; }

    public bool CursorOnSideOfCliff => _lastKnownRaycastResult.SideHit.HasValue && !_raycastInterceptedByCollider;
    public HexDirection CursorWallDirection => _lastKnownRaycastResult.SideHit.Value;

    private HexRaycastResult _lastKnownRaycastResult;
    private bool _raycastInterceptedByCollider;
    private ActionType QueuedActionType;
    private FloatHexTile? QueuedActionTarget;
    private HexDirection? QueuedWallDirection;
    public bool HasQueuedAction => QueuedActionTarget.HasValue;
    public HoldToMoveController HoldToMoveController { get; private set; }
    private float _primaryPressedTimestamp;
    private FloatHexTile? _lastPrimaryTarget;
    private Vector2 _lockedCursorPosition;
    private const float PrimaryHoldTime = 0.3f;

    // If the interval between MouseDown and MouseUp is < ClickGracePeriod
    // We will use the raycast destination calculated on MouseDown to
    // Restart pathfinding towards that destination on MouseUp.
    private const float ClickGracePeriod = 0.8f;


    #region Init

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

        PlayerSignOutHandler.SignedOut += OnPlayerSignOut;
        PlayerSignInHandler.SignedIn += OnPlayerSignIn;
    }

    private void OnDestroy()
    {
        PlayerSignOutHandler.SignedOut -= OnPlayerSignOut;
        PlayerSignInHandler.SignedIn -= OnPlayerSignIn;
    }

    private void OnPlayerSignOut()
    {
        enabled = false;
        if (Player.Local?.Animator?.TraversalAnimator != null)
        {
            Player.Local.Animator.TraversalAnimator.OnBlockingTransitionEnded -= TraversalAnimator_OnBlockingTransitionEnded;
        }
    }

    private void OnPlayerSignIn()
    {
        enabled = true;
        Player.Local.Animator.TraversalAnimator.OnBlockingTransitionEnded += TraversalAnimator_OnBlockingTransitionEnded;
    }

    public void Init()
    {
        _moveInteract = new MoveInteractRecognizer
        {
            OnRecognize = (mousePosition) => PrimaryOnPress(mousePosition, ActionType.ActionOrMove),
            OnHold = (mousePosition) => PrimaryOnHold(mousePosition, ActionType.ActionOrMove),
            OnRelease = (mousePosition) => PrimaryOnRelease(mousePosition),
        };
        _target = new TargetRecognizer
        {
            OnRecognize = (mousePosition) => OnClick(ActionType.Target, mousePosition),
        };
        _move = new MoveRecognizer
        {
            OnRecognize = (mousePosition) => PrimaryOnPress(mousePosition, ActionType.Move),
            OnHold = (mousePosition) => PrimaryOnHold(mousePosition, ActionType.Move),
            OnRelease = (mousePosition) => PrimaryOnRelease(mousePosition),
        };
        _secondaryClick = new SecondaryClickRecognizer
        {
            OnLongClickRecognized = mousePosition => OnClick(ActionType.ContextMenu, mousePosition),
        };

        _collidersLayerMask = LayerMask.GetMask("BuildingColliders", "ResourceColliders", "CharacterCollider", "EnemyColliders");
        _moveCollidersLayerMask = LayerMask.GetMask("CharacterCollider");

        _camera = MainSceneController.Shared.Camera;
        _cameraController = MainSceneController.Shared.CameraController;

        _clickIndicator = Instantiate(_clickIndicatorPrefab);
        _waterClickIndicator = Instantiate(_waterClickIndicatorPrefab);
        _rightClickIndicator = Instantiate(_rightClickIndicatorPrefab);
        _waterClickIndicator.gameObject.SetActive(false);
        _rightClickIndicator.gameObject.SetActive(false);
        HoldToMoveController = new HoldToMoveController();

        HotkeysActions.BasicControls.Interact.performed += Interact_OnPerformed;
        HotkeysActions.BasicControls.CameraPan.started += CameraPan_OnStarted;
        HotkeysActions.BasicControls.CameraPan.canceled += CameraPan_OnCanceled;

        InitInput();
    }

    // Input
    private void InitInput()
    {
        // This should kind of be the highest priority
        // It also doesn't prevent other things from being handled
        GameInputManager.Shared.Register(HandleInput, 100);

        EmoteController.Init(OnEmote);
    }

    #endregion


    #region Input

    private bool HandleInput()
    {
        if (!Enabled)
        {
            return false;
        }

        if (MainSceneController.Shared.BuildMode)
        {
            _primaryPressedTimestamp = 0;
            _ignoreHold = true;
            return false;
        }

        if (HandlingInput)
        {
            if (ActionsAllowed)
            {
                _secondaryClick.Handle();
            }

            _target.Handle();
            _moveInteract.Handle(_ignoreHold);
            _move.Handle(_ignoreHold);
        }

        return false;
    }


    private void PrimaryOnPress(Vector3 mousePosition, ActionType actionType)
    {
        if (!_ignoreInputUntilMouseUp)
        {
            _primaryPressedTimestamp = Time.time;
            _ignoreHold = false;

            // On press we want to immediately start pathfinding
            _lastPrimaryTarget = OnClick(actionType, mousePosition);
        }
    }

    private bool _holdingFromMove;
    private void PrimaryOnHold(Vector3 mousePosition, ActionType actionType)
    {
        if (WasdController.IsMoving)
        {
            HoldMove = false;
            return;
        }

        //prevent Move & Move + Interact triggering hold to move twice
        if (_holdingFromMove && actionType == ActionType.ActionOrMove) return;
        if (!_ignoreInputUntilMouseUp && _primaryPressedTimestamp > 0 && Time.time >= _primaryPressedTimestamp + PrimaryHoldTime)
        {
            OnHold(mousePosition, false);
            _holdingFromMove = actionType == ActionType.Move;
        }
    }

    private void PrimaryOnRelease(Vector3 mousePosition)
    {
        _holdingFromMove = false;
        if (WasdController.IsMoving) HoldMove = false;
        if (!WasdController.IsMoving && !_ignoreInputUntilMouseUp)
        {
            // If the time between Pressed and Released is relatively small
            // we are going to pathfind to the Pressed location.
            // Else we stop hold to move, which stops the character in place.
            if (Time.time <= _primaryPressedTimestamp + ClickGracePeriod)
            {
                if (HoldMove)
                {
                    OnHold(mousePosition, true); //End HTM
                }
                return;
            }
            if (_primaryPressedTimestamp > 0 && Time.time >= _primaryPressedTimestamp + PrimaryHoldTime)
            {
                OnHold(mousePosition, true);
            }
        }
        _ignoreInputUntilMouseUp = false;
    }

    private FloatHexTile? OnClick(ActionType type, Vector3 mousePosition, bool hideClickIndicator = false)
    {
        if (!Enabled)
        {
            return null;
        }

        if (WasdController.IsMoving && type != ActionType.Target)
        {
            if (type != ActionType.Action)
            {
                return null;
            }

            // Animal interactions stage attacks; other interactions only select while running.
            if (!EnemyState.TryGet(MouseHover.HoveredEntityId, out _)) type = ActionType.Target;
        }

        if (MobileEntityState.Get(Player.LocalEntityId).Location.DistanceTo(Player.Local.LocalFloatCoordinates) > _predictiveMovementMaxDistance)
        {
            UIState.ShowBannerNotification("Your position is out of sync. The server could be under heavy load or you might be disconnected", NotificationSeverity.ActionDenied);
            _ignoreInputUntilMouseUp = true;
            return null;
        }

        _hideClickIndicator = hideClickIndicator;

        _positionOfLastTrigger = mousePosition;

        return ProcessRaycast(type);
    }

    private void OnHold(Vector3 mousePosition, bool isEnd)
    {
        if (!Enabled || IsPaving || IsPillarShaping || ExpandingClaim != 0)
        {
            return;
        }

        if (MobileEntityState.Get(Player.LocalEntityId).Location.DistanceTo(Player.Local.LocalFloatCoordinates) > _predictiveMovementMaxDistance)
        {
            UIState.ShowBannerNotification("Your position is out of sync. The server could be under heavy load or you might be disconnected", NotificationSeverity.ActionDenied);
            _ignoreInputUntilMouseUp = true;
            return;
        }

        if (!HoldMove)
        {
            // Clear the current move complete callback as we start the hold to move
            // (this prevents the player from hold-to-moving towards a targeted building site or extraction node and do it on the fly)
            if (DeployableEntity.Local != null)
            {
                DeployableEntity.Local.StopMove(false, false);
            }
            else
            {
                Player.Local.StopMove(false, false, false);
            }
        }

        bool wasHoldMove = HoldMove;
        HoldMove = !isEnd;
        if (HoldMove & !wasHoldMove)
        {
            HoldToMoveController.OnStartHolding();
        }

        HoldToMoveController.Move(_cameraController, mousePosition, isEnd);
    }

    private void Interact_OnPerformed(InputAction.CallbackContext context)
    {
        if (Mouse.current == null || RishInput.HasPointerOver(!CameraController.Instance.ShowingMap) || HotkeysActions.BasicControls.CameraPan.WasCompletedThisFrame())
        {
            return;
        }

        OnClick(ActionType.Action, Mouse.current.position.ReadValue());
    }

    private void CameraPan_OnStarted(InputAction.CallbackContext context)
    {
        MouseHover.Shared.Disable();
        Cursor.visible = false;
        // Cursor.lockState = CursorLockMode.Confined;

        if (Mouse.current != null)
        {
            _lockedCursorPosition = Mouse.current.position.ReadValue();
        }
    }

    private void CameraPan_OnCanceled(InputAction.CallbackContext context)
    {
        MouseHover.Shared.Enable();
        Cursor.visible = true;
        // Cursor.lockState = CursorLockMode.None;

        if (Mouse.current != null)
        {
            Mouse.current.WarpCursorPosition(_lockedCursorPosition);
        }
    }

    #endregion


    public enum ActionType { Action, Move, ContextMenu, ActionOrMove, Target }

    private HexCoordinates? Raycast(Vector3 raySource, ActionType type)
    {
        var inputRay = _camera.ScreenPointToRay(raySource);

        var groundHit = MainSceneController.Shared.Raycast(inputRay, out var result);

        // Cap the raycast distance to the ground distance (or default distance if we don't hit the ground)
        float raycastDistance = groundHit ? Mathf.Min(result.DistanceToHit, result.DistanceToHitSeabed) : MaxRaycastDistance;

        var collidersLayerMask = type == ActionType.Move ? _moveCollidersLayerMask : _collidersLayerMask;

        if (MainSceneController.Shared.RaycastPhysicsForPlayerAction(inputRay, out var hit, collidersLayerMask, raycastDistance))
        {
            var hitCollider = hit.collider;
            if (hitCollider != null)
            {
                return HexCoordinates.FromCollider(hitCollider);
            }
        }
        else if (groundHit)
        {
            return HexCoordinates.FromPosition(result.HitPoint, Dimensions.CurrentDimensionId);
        }

        return null;
    }

    private FloatHexTile? RaycastFloat(Vector3 raySource, ActionType type)
    {
        var inputRay = _camera.ScreenPointToRay(raySource);

        var groundHit = MainSceneController.Shared.Raycast(inputRay, out _lastKnownRaycastResult);
        _raycastInterceptedByCollider = false;

        // Cap the raycast distance to the ground distance (or default distance if we don't hit the ground)
        float raycastDistance = groundHit ? Mathf.Min(_lastKnownRaycastResult.DistanceToHit, _lastKnownRaycastResult.DistanceToHitSeabed) : MaxRaycastDistance;

        var collidersLayerMask = type == ActionType.Move ? _moveCollidersLayerMask : _collidersLayerMask;

        if (MainSceneController.Shared.RaycastPhysicsForPlayerAction(inputRay, out var hit, collidersLayerMask, raycastDistance))
        {
            var hitCollider = hit.collider;
            if (hitCollider != null)
            {
                _raycastInterceptedByCollider = true;
                return FloatHexTile.FromCollider(hitCollider, Dimensions.CurrentDimensionId);
            }
        }
        else if (groundHit)
        {
            return FloatHexTile.FromPosition(_lastKnownRaycastResult.HitPoint, Dimensions.CurrentDimensionId);
        }

        return null;
    }

    private FloatHexTile? ProcessRaycast(ActionType type)
    {
        var target = RaycastFloat(_positionOfLastTrigger, type);
        if (target.HasValue)
        {
            // Only local-world raycasts can provide a cliff side for this click.
            HexDirection? wallDirection = !_cameraController.ShowingMap && CursorOnSideOfCliff ? CursorWallDirection : null;
            OnGroundClick?.Invoke(target.Value);
            OnSelectImmediate(type, target.Value, wallDirection);
        }
        return target;
    }

    public void SelectCell(FloatHexTile? target)
    {
        _selected = target;

        if (target.HasValue)
        {
            var coordinates = target.Value;
            var position = coordinates.ParentSmallTile.ToCenterPosition(elevation: TerrainChunks.GetElevation(coordinates.ParentLargeTile));
            _rightClickIndicator.transform.SetParent(transform, false);
            _rightClickIndicator.transform.position = position + new Vector3(0, 0.1f * HexMetrics.ElevationStep, 0);
            _rightClickIndicator.transform.localScale = Vector3.one;
            _rightClickIndicator.gameObject.SetActive(true);
        }
        else
        {
            //Disable indicator when not selecting a target
            _rightClickIndicator.gameObject.SetActive(false);
        }
    }

    private void ClearSelecting()
    {
        _selecting = null;
        _rightClickIndicator.gameObject.SetActive(false);
    }

    public void HighlightCell(FloatHexTile target)
    {
        var position = target.ToCenterPosition(elevation: HexTerrainUtil.GetElevationOrWaterLevel(target.ToCenterPosition()));
        PlayClickIndicatorEffect(position);
    }

    public void HighlightCell(SmallHexTile target)
    {
        var position = target.ToCenterPosition(elevation: TerrainChunks.GetElevation(target));
        PlayClickIndicatorEffect(position);
    }

    private void PlayClickIndicatorEffect(Vector3 position)
    {
        if (_hideClickIndicator)
        {
            return;
        }

        _clickIndicator.transform.position = position;
        _clickIndicator.EmitOnce();
    }

    public void DisableRightClickIndicator()
    {
        _rightClickIndicator.gameObject.SetActive(false);
    }

    private void OnEmote(int emoteId)
    {
        HexCoordinates? face = null;
        if (!RishInput.HasPointerOver())
        {
            face = Raycast(Input.mousePosition, ActionType.Move);
        }

        RequestManager.Shared.Emote(emoteId, face);
    }

    private void TraversalAnimator_OnBlockingTransitionEnded()
    {
        StartCoroutine(FireQueuedActionDelayed());
    }

    private IEnumerator FireQueuedActionDelayed()
    {
        yield return null; //ClimbAnimator needs time to send ClimbEnd
        if (QueuedActionTarget.HasValue)
        {
            var type = QueuedActionType;
            var target = QueuedActionTarget.Value;
            var wallDirection = QueuedWallDirection;
            ClearQueuedAction();
            OnSelect(type, target, wallDirection: wallDirection);
        }
    }

    private void QueueAction(ActionType type, FloatHexTile target, HexDirection? wallDirection)
    {
        QueuedActionType = type;
        QueuedActionTarget = target;
        QueuedWallDirection = wallDirection;
    }

    private void ClearQueuedAction()
    {
        QueuedActionTarget = null;
        QueuedWallDirection = null;
    }

    public void CancelMoveInstant()
    {
        //Assumes server message is sent elsewhere
        HoldMove = false;
        ClearQueuedAction();
        _primaryPressedTimestamp = 0f;
        if (_moveInteract.Holding)
        {
            _ignoreInputUntilMouseUp = true;
        }
    }

    public void DisableHoldToMoveOnce()
    {
        HoldMove = false;
        _ignoreInputUntilMouseUp = true;
    }

    public void ReenableHoldToMove()
    {
        // Let's assume we're holding move when climbing. It will get reset instantly if we're not.
        // Note: this is disabled under WASD movement since the hold-to-move mouse input won't clear the flag
        if (!WasdController.IsControlScheme)
        {
            HoldMove = true;
            HoldToMoveController.OnStartHolding();    // Stamp current position as "last sent"
        }
        _primaryPressedTimestamp = 1f;  // needs to be > 0 to allow "continue" the hold-to-move
        _ignoreInputUntilMouseUp = false;
    }


    #region Debug

#if UNITY_EDITOR
    public void DbgReplayAction()
    {
        //StartCoroutine(DbgReplayActionCoroutine());
    }

    public IEnumerator DbgReplayActionCoroutine()
    {
        yield return new WaitForSeconds(0.2f);
        /*
        System.IO.BinaryReader br = new System.IO.BinaryReader(new System.IO.FileStream("dbgReplay.txt", System.IO.FileMode.Open));
        FloatHexTile playerPos = new FloatHexTile(new OffsetCoordinates(br.ReadInt32(), br.ReadInt32(), br.ReadUInt32()));
        var actionType = (ActionType)br.ReadInt32();
        var targetPos = new FloatHexTile(new OffsetCoordinates(br.ReadInt32(), br.ReadInt32(), br.ReadUInt32()));
        br.Close();

        OnSelectImmediate(actionType, targetPos);
        //*/
    }

    private void DbgSaveReplay(ActionType type, FloatHexTile target)
    {
        /*
        System.IO.BinaryWriter bw = new System.IO.BinaryWriter(new System.IO.FileStream("dbgReplay.txt", System.IO.FileMode.Create));
        bw.Write(Player.Local.FloatCoordinates.Coordinates.ToOffsetCoordinates().X);
        bw.Write(Player.Local.FloatCoordinates.Coordinates.ToOffsetCoordinates().Z);
        bw.Write(Player.Local.FloatCoordinates.Coordinates.ToOffsetCoordinates().Dimension);
        bw.Write((int)type);
        bw.Write(target.Coordinates.ToOffsetCoordinates().X);
        bw.Write(target.Coordinates.ToOffsetCoordinates().Z);
        bw.Write(target.Coordinates.ToOffsetCoordinates().Dimension);
        bw.Close();
        //*/
    }
#endif

    #endregion
}