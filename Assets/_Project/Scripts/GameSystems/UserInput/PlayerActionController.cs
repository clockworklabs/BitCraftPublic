using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public partial class PlayerActionController : MonoBehaviour
{
    public event Action<int> OnPaving;
    public event Action<int> OnPillarShaping;
    public ulong ExpandingClaim { get; private set; }

    public bool IsPaving { get; private set; }
    public int PavementId { get; private set; }

    private SmallHexTile PavementSelectedTile;

    public bool IsPillarShaping { get; private set; }
    public int PillarShapeId { get; private set; }
    private LargeHexTile PillarSelectedTile;

    public bool AllowRightClickExtract { get; set; } = true;
    public bool PrimaryActionAllowed { get; set; } = true;
    public bool SecondaryActionAllowed { get; set; } = true;

    public bool IsSettingRespawn { get; private set; }

    public List<AbilityBase> AvailableAbilities = new List<AbilityBase>();
    private readonly HashSet<AbilityBase> _targetedEntityAbilities = new();
    private readonly Dictionary<AbilityBase, (ulong entityId, bool isGm)> _abilitySources = new();

    #region Input
    public void OnSelectImmediate(ActionType type, FloatHexTile target, HexDirection? wallDirection = null)
    {
        if (GameInitializer.Shared.IsReconnecting) return;

        //Some player actions (mostly transitions) are blocking, meaning player shouldn't be allowed to move / change path while they're doing that action.
        //Those actions, however, still need to have immediate feedback. Player should also be allowed to do non-pathfinding actions. This is where this method comes in.
        //This method is called immediately after player input and handles all the visual feedback as well as determines if a player should be allowed to do a specific action.
        //If player is in the middle of a blocking animation, this method will queue player's input and handle it once the animation ends. Otherwise input is handled immediately.
        //Actual player actions are handled in OnSelect

        if (_cameraController.ShowingMap)
        {
            switch (type)
            {
                case ActionType.Action:
                case ActionType.Target:
                    return;
                case ActionType.ActionOrMove:
                    type = ActionType.Move;
                    break;
            }
        }

        var realType = type;
        if (type == ActionType.ActionOrMove)
        {
            type = ActionType.Action;
        }

        List<ContextualEntry> actions = null;
        ContextualEntry defaultAction = default;
        ulong selectedEntityId = 0;
        void performOrQueueAction()
        {
            if (Player.Local.Animator.TraversalAnimator.IsPlayingBlockingTransition)
            {
                QueueAction(realType, target, wallDirection);
            }
            else
            {
                OnSelect(realType, target, actions, defaultAction, selectedEntityId, wallDirection);
            }
        }

        // CTRL + left-click tries targetting most agressive enemy first, then the closest to the clicked hex
        if (type == ActionType.Action && MouseHover.CombatMode)
        {
            // Scan for enemies within a range of 3 of selected tile.
            var bestScore = 0;
            SmallHexTile best = new SmallHexTile();
            var targetCoord = (SmallHexTile)target;
            foreach (var enemyState in SpacetimeService.conn.Db.EnemyState.Iter())
            {
                if (GameState.CoordinatesFloat(enemyState.EntityId).DistanceTo(target) <= 3)
                {
                    var coord = GameState.CoordinatesFloat(enemyState.EntityId).ParentSmallTile;
                    var score = (EnemyDesc.Get(enemyState.EnemyType).AggroRange > 0 ? 100 : 10) -
                                coord.DistanceTo(targetCoord);
                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = coord;
                    }
                }
            }

            if (best != null)
            {
                target = (FloatHexTile)best;
            }
        }

        if (IsPaving || IsPillarShaping)
        {
            performOrQueueAction();
            return;
        }

        //This needs to stay here as it's used by visual feedback
        var actionsAllowed = ActionsAllowed && realType != ActionType.Move;
        actions = GetActions(target, realType, actionsAllowed, out defaultAction, out selectedEntityId, out target, out var moveTargetFloat, wallDirection);

        //make sure default action is always first
        if (actions != null &&
            actions.Any() &&
            (type == ActionType.Action || type == ActionType.ActionOrMove) &&
            !string.IsNullOrEmpty(defaultAction.label) &&
            !actions[0].label.Equals(defaultAction.label))
        {
            var defaultIndex = actions.FindIndex(a => a.label.Equals(defaultAction.label));
            if (defaultIndex >= 0)
            {
                actions.RemoveAt(defaultIndex);
                actions.Insert(0, defaultAction);
            }
        }

        // This is terrible and won't survive localization.
        bool isClimbAction = actions?.Count > 0 && (actions[0].label == "Climb" || actions[0].label == "Climb Down");

        if (type == ActionType.Action || type == ActionType.Move)
        {
            DisableRightClickIndicator();
        }

        if (actions == null || actions.Count == 0 || (actions.Count == 1 && (actions[0].label == "Walk" && (type == ActionType.ContextMenu || type == ActionType.Target))))
        {
            DisableRightClickIndicator();
            return;
        }

        if (type == ActionType.Move)
        {
            target = moveTargetFloat;

            if (isClimbAction)
            {
                DisableHoldToMoveOnce();
            }

            //if (DeployableEntity.Local != null || actions[0].label == "Walk" || isClimbAction)
            {
                //Actual move invocation is done in OnSelect
                performOrQueueAction();
                HighlightCell(moveTargetFloat);

                if (_cameraController.ShowingMap)
                    UIEvents.RaiseEvent(UIEventType.PlayerMoveOnMap);
            }

            return;
        }

        if (!actionsAllowed || type == ActionType.Action && !PrimaryActionAllowed ||
            type == ActionType.ContextMenu && !SecondaryActionAllowed)
        {
            return;
        }

        if (type == ActionType.Action)
        {
            if (selectedEntityId != 0)
            {
                TargetManager.ServerTargetChange(selectedEntityId);
            }

            //Actual action invocation is done in OnSelect
            performOrQueueAction();
            if (defaultAction.action == null && realType == ActionType.ActionOrMove && actions.Count() > 0)
            {
                if (GetMoveAction(actions, out var action))
                {
                    HighlightCell(target);
                    return;
                }
            }

            return;
        }

        if (type == ActionType.ContextMenu || type == ActionType.Target)
        {
            SelectCell(target);
            if (!_selected.HasValue)
            {
                return;
            }
        }

        TargetManager.LocalTargetChange(selectedEntityId);
        if (type == ActionType.Target)
        {
            return;
        }

        var resourceDeposit = ResourceState.GetComponentAtLocation((SmallHexTile)target);
        var contextPosition = new Vector3(_positionOfLastTrigger.x, Screen.height - _positionOfLastTrigger.y, _positionOfLastTrigger.z);

        if (resourceDeposit != null)
        {
            UIState.ShowWorldContextMenu(contextPosition, actions, () => SelectCell(null));
        }
        else
        {
            var targetLargeTile = target.ParentLargeTile;
            var terrainChunk = TerrainChunks.GetTerrainChunk(targetLargeTile);
            if (terrainChunk == null)
            {
                return;
            }

            var terrainChunkIndex = terrainChunk.GetIndex(targetLargeTile);

            string infoMessage = null;
            if (terrainChunk.IsSubmerged(terrainChunkIndex))
            {
                infoMessage = "Water\n";
            }
            else
            {
                var building = BuildingState.GetBuildingState((SmallHexTile)target, true);
                if (building != null)
                {
                    infoMessage = $"{{0}}\n|~{building.Description.Name}";
                }
                else
                {
                    var projectSite = ProjectSiteState.GetProjectSiteAt((SmallHexTile)target);
                    if (projectSite != null)
                    {
                        if (projectSite.ConstructionRecipeId != 0)
                        {
                            var recipe = SpacetimeService.conn.Db.ConstructionRecipeDesc.Id.Find(projectSite.ConstructionRecipeId);
                            var buildingDescription = SpacetimeService.conn.Db.BuildingDesc.Id.Find(recipe.BuildingDescriptionId);
                            infoMessage = $"{{0}}\n|~{buildingDescription}";
                        }
                        else
                        {
                            var recipe = SpacetimeService.conn.Db.ResourcePlacementRecipeDesc.Id.Find(projectSite.ResourcePlacementRecipeId);
                            var resourceDescription = SpacetimeService.conn.Db.ResourceDesc.Id.Find(recipe.ResourceDescriptionId);
                            infoMessage = $"{{0}}\n|~{resourceDescription}";
                        }
                    }
                }
            }

            // info about terrain cell
            var offsetCoordinates = targetLargeTile.ToOffsetCoordinates();
            var coordString = $"( N {{0}}, E {{1}} )|~{offsetCoordinates.Z}|~{offsetCoordinates.X}";

            infoMessage += coordString;
            UIState.ShowWorldContextMenu(contextPosition, actions, () => SelectCell(null));
            // BitCraftApp.Shared.ShowContextMenu(new ContextMenuData
            // {
            //     actions = actions,
            //     onCancel = () => SelectCell(null),
            //     infoMessage = infoMessage,
            //     position = _positionOfLastTrigger
            // });
        }

        performOrQueueAction();
    }

    private bool GetMoveAction(List<ContextualEntry> actions, out ContextualEntry action)
    {
        var moveAbility = AvailableAbilities.Find(a => a is AbilityMove);
        if (moveAbility != null)
        {
            action = moveAbility.ToContextual();
            return true;
        }
        action = default;
        return false;
    }

    private void OnSelect(ActionType type, FloatHexTile target, List<ContextualEntry> actions = null, ContextualEntry defaultAction = default, ulong selectedEntityId = 0, HexDirection? wallDirection = null)
    {
#if UNITY_EDITOR
        if (_recordReplay && type != ActionType.ContextMenu)
        {
            //Save state to make actions replayable
            DbgSaveReplay(type, target);
        }
#endif

        var realType = type;
        if (type == ActionType.ActionOrMove)
        {
            type = ActionType.Action;
        }

        if (IsPaving || IsPillarShaping)
        {
            return;
        }

        //If this is a queued input we don't want to reuse `actions` from OnSelectImmediate as game state may have changed and those actions may no longer be valid
        var actionsAllowed = ActionsAllowed && type != ActionType.Move;
        var moveTargetFloat = new FloatHexTile();
        actions ??= GetActions(target, type, actionsAllowed, out defaultAction,
            out selectedEntityId, out target, out moveTargetFloat, wallDirection);

        if (type == ActionType.Action && selectedEntityId != 0)
        {
            ChangeTarget(selectedEntityId, false);

            if (realType == ActionType.ActionOrMove)
            {
                _hideClickIndicator = true;
            }
        }

        if (actions == null || !actions.Any())
        {
            return;
        }

        if (type == ActionType.Move)
        {
            if (GetMoveAction(actions, out var action))
            {
                action.action?.Invoke();
            }
            return;
        }

        if (!actionsAllowed || type == ActionType.Action && !PrimaryActionAllowed ||
            type == ActionType.ContextMenu && !SecondaryActionAllowed)
        {
            return;
        }

        if (type == ActionType.Action)
        {
            if (defaultAction.action == null && realType == ActionType.ActionOrMove && actions.Count() > 0)
            {
                if (GetMoveAction(actions, out var action))
                {
                    action.action?.Invoke();
                    HighlightCell(moveTargetFloat);
                    return;
                }
            }

            defaultAction.action?.Invoke();
            UIEvents.RaiseEvent(UIEventType.DefaultContextAction);
            return;
        }
    }

    public static bool CanClaimTile(SmallHexTile tile, ulong claimEntityId)
    {
        var claim = ClaimState.Get(claimEntityId);
        var center = claim.LocalState.Location;
        return SmallHexTile.SimpleRaycast(tile, center, (t) =>
        {
            var c = ClaimTileState.TryGetClaimOnTile(t);
            return c == 0 | c == claimEntityId;
        });
    }

    private static void ChangeTarget(ulong selectedEntityId, bool showErrorNotifications)
    {
        if (EnemyState.TryGet(selectedEntityId, out var enemyState))
        {
            //verify proper weapon is equipped
            var matchingWeapon = WeaponUtil.GetWeaponForEnemy(Player.Local.State, enemyState);

            if (matchingWeapon == null)
            {
                if (showErrorNotifications)
                {
                    var weaponType = enemyState.Description.Huntable ? "hunting" : "combat";
                    UIState.ShowBannerNotification($"Requires a {{0}} weapon equipped to engage this creature|~{weaponType}", NotificationSeverity.ActionDenied);
                }

                return;
            }

            //verify tier
            var enemyTier = enemyState.Description.Tier;
            if (enemyTier > WeaponDesc.Get(matchingWeapon.ItemId).Tier)
            {
                if (showErrorNotifications)
                {
                    UIState.ShowBannerNotification($"Requires a Tier {{0}} weapon to attack|~{enemyTier}", NotificationSeverity.ActionDenied);
                }

                return;
            }
        }

        TargetManager.LocalTargetChange(selectedEntityId);
    }

    public void StartPaving(int pavementId)
    {
        if (!IsPaving)
        {
            GameInputManager.Shared.Register(PavingHandleInput, 10);
        }

        IsPaving = true;
        ExpandingClaim = 0;
        PavementId = pavementId;
        // DAB Commented out
        //RequestManager.Shared.CancelQueue();
        BorderRenderer.IncrementAllBordersVisibilityCounter();

        OnPaving?.Invoke(pavementId);
    }

    public void StartExpandingClaim(int claimActionId, ulong claimEntityId)
    {
        StartPaving(claimActionId);
        ExpandingClaim = claimEntityId;
    }

    public void StopPaving()
    {
        if (!IsPaving)
        {
            return;
        }

        ClearQueuedAction();
        GameInputManager.Shared.Unregister(PavingHandleInput);
        FootprintRenderer.RemoveTile(PavementId);
        BorderRenderer.DecrementAllBordersVisibilityCounter();
        IsPaving = false;
        ExpandingClaim = 0;
        PavementId = 0;

        OnPaving?.Invoke(-1);
    }

    public void StartPillarShaping(int pillarShapeId)
    {
        if (!IsPillarShaping)
        {
            GameInputManager.Shared.Register(PillarShapingHandleInput, 10);
        }

        IsPillarShaping = true;
        PillarShapeId = pillarShapeId;
        // DAB Commented out
        //RequestManager.Shared.CancelQueue();
        BorderRenderer.IncrementAllBordersVisibilityCounter();

        OnPillarShaping?.Invoke(pillarShapeId);
    }

    public void StopPillarShaping()
    {
        if (!IsPillarShaping)
        {
            return;
        }

        PillarShapingState.ClearOverride();

        ClearQueuedAction();
        GameInputManager.Shared.Unregister(PillarShapingHandleInput);
        FootprintRenderer.RemoveLargeTile(PillarShapeId);
        BorderRenderer.DecrementAllBordersVisibilityCounter();
        IsPillarShaping = false;
        PillarShapeId = 0;

        OnPillarShaping?.Invoke(-1);
    }
    public bool PavingHandleInput()
    {
        if (!MouseHover.Shared.GetBuildingGroundCoordinates(out var coord))
        {
            return false;
        }

        FootprintRenderer.RemoveTile(PavementId);
        FootprintRenderer.AddTile(PavementId, (SmallHexTile)coord, FootprintRenderer.TileFootprintType.Paving);

        if (!Input.GetMouseButtonDown(0))
        {
            return false;
        }

        PavementSelectedTile = (SmallHexTile)coord;
        if (PavementId == -1) //Remove pavement
        {
            // This is the simplest way to use the current paving and control scheme without rewriting a full Rish interface.
            // Once the UX is defined, we might get rid of that and add a few hundreds lines of code instead.
            if (ExpandingClaim != 0)
            {
                RequestManager.Shared.ClaimRemoveTile(PavementSelectedTile);
                return true;
            }

            var ability = new AbilityPavingRemove((FloatHexTile)PavementSelectedTile);
            if (!ability.TryExecute(out var error))
            {
                UIState.ShowBannerNotification(error, NotificationSeverity.ActionDenied);
            }
        }
        else
        {
            // This is the simplest way to use the current paving and control scheme without rewriting a full Rish interface.
            // Once the UX is defined, we might get rid of that and add a few hundreds lines of code instead.
            if (ExpandingClaim != 0)
            {
                if (CanClaimTile(PavementSelectedTile, ExpandingClaim))
                {
                    RequestManager.Shared.ClaimAddTile(PavementSelectedTile, ExpandingClaim);
                }
                else
                {
                    UIState.ShowBannerNotification("Cannot claim tiles that would partially surround another claim", NotificationSeverity.ActionDenied);
                }
                return true;
            }

            var isGameMaster = false;
#if !BITCRAFT_PRODUCTION
            isGameMaster = CheatModes.IsGameMaster && CheatModes.PlaceBuilding;
#endif
            var ability = new AbilityPavingAdd((FloatHexTile)PavementSelectedTile, PavementId, isGameMaster);
            if (!ability.TryExecute(out var error))
            {
                UIState.ShowBannerNotification(error, NotificationSeverity.ActionDenied);
            }
        }

        return true;
    }

    public bool PillarShapingHandleInput()
    {
        if (!MouseHover.Shared.GetBuildingGroundCoordinates(out var coord))
        {
            return false;
        }

        FootprintRenderer.RemoveLargeTile(PillarShapeId);
        var largeHexTile = ((SmallHexTile)coord).ParentLargeTile;
        PillarShapingState.AddOverride(largeHexTile, PillarShapeId);
        FootprintRenderer.AddLargeTile(PillarShapeId, largeHexTile, FootprintRenderer.TileFootprintType.PillarShaping);

        if (!Input.GetMouseButtonDown(0))
        {
            return false;
        }

        PillarSelectedTile = ((SmallHexTile)coord).ParentLargeTile;
        if (PillarShapeId == -1) //Remove pillar shaping
        {
            var ability = new AbilityPillarShapingRemove((FloatHexTile)PillarSelectedTile.CenterTile);
            if (!ability.TryExecute(out var error))
            {
                UIState.ShowBannerNotification(error, NotificationSeverity.ActionDenied);
            }
        }
        else
        {
            var isGameMaster = false;
#if !BITCRAFT_PRODUCTION
            isGameMaster = CheatModes.IsGameMaster && CheatModes.PlaceBuilding;
#endif
            var ability = new AbilityPillarShapingAdd((FloatHexTile)PillarSelectedTile.CenterTile, PillarShapeId, isGameMaster);
            if (!ability.TryExecute(out var error))
            {
                UIState.ShowBannerNotification(error, NotificationSeverity.ActionDenied);
            }
        }

        return true;
    }


    public FloatHexTile? GetFloatHexTileOnMapMouseHover()
    {
        if (!_cameraController.ShowingMap)
        {
            return null;
        }

        Vector3 mousePosition = Input.mousePosition;
        return RaycastFloat(mousePosition, ActionType.Move);
    }

    public Vector2Int? GetFloatHexTileOnMapMouseHoverAsNECoordinates()
    {
        FloatHexTile? floatHexTile = GetFloatHexTileOnMapMouseHover();

        if (!floatHexTile.HasValue)
        {
            return null;
        }

        var coordinates = floatHexTile.Value.ParentLargeTile.ToOffsetCoordinates();
        var N = coordinates.Z;
        var E = coordinates.X;

        Vector2Int coordinatesNE = new Vector2Int(N, E);

        return coordinatesNE;
    }

    #endregion


    #region Actions

    private void AddAbilityIfEnabled(AbilityBase ability, bool isTargetedEntityAbility = false, ulong sourceEntityId = 0, bool isGm = false)
    {
        if (ability.IsEnabled())
        {
            AvailableAbilities.Add(ability);
            if (sourceEntityId != 0 || isGm) _abilitySources.Add(ability, (sourceEntityId, isGm));
            if (isTargetedEntityAbility)
            {
                _targetedEntityAbilities.Add(ability);
            }
        }
    }

    public List<ContextualEntry> GetActions(FloatHexTile targetFloat, ActionType actionType, bool actionsAllowed, out ContextualEntry defaultAction, out ulong selectedEntityId, out FloatHexTile modifiedTargetFloat, out FloatHexTile moveTargetFloat, HexDirection? wallDirection = null)
    {
        FloatHexTile? groundTarget = null;
        var targets = actionType == ActionType.ContextMenu && Enabled ? GetContextMenuTargets(out groundTarget) : null;
        var hasRaycastTargets = targets?.Count > 0;
        var locationTarget = groundTarget ?? targetFloat;

        // TODO => add Player.Local.State.CanDoAdvancedActions() in abilties where needed

        AvailableAbilities.Clear();
        _targetedEntityAbilities.Clear();
        _abilitySources.Clear();

        defaultAction = new ContextualEntry();
        selectedEntityId = hasRaycastTargets ? targets[0].entityId : MouseHover.HoveredEntityId;
        moveTargetFloat = targetFloat;

        if (hasRaycastTargets)
        {
            targetFloat = targets[0].location;
            moveTargetFloat = FloatHexTile.FromPosition(targets[0].hitPoint, Dimensions.CurrentDimensionId);
        }
        else if (MouseHover.HasHoveredEntity)
        {
            targetFloat = MouseHover.HoveredEntityLocation;
        }

        if (!hasRaycastTargets && actionsAllowed && MouseHover.HoveredHitPoint != null)
        {
            moveTargetFloat = FloatHexTile.FromPosition(MouseHover.HoveredHitPoint.Value, Dimensions.CurrentDimensionId);
        }

        modifiedTargetFloat = targetFloat;

        if (!Enabled)
        {
            return null;
        }

        AbilityBase ability;
        if (hasRaycastTargets)
        {
            foreach (var candidate in targets)
            {
                AddContextMenuEntityAbilities(candidate.entityId, candidate.location);
                AddCheatAbilities(candidate.location, candidate.entityId, includeLocation: false);
                AddDebugAbilities(candidate.location, candidate.entityId, entityOnly: true);
            }
        }
        else
        {
            locationTarget = targetFloat;
        }

        // Mobility Abilities
        if (Player.Local.FloatCoordinates != (hasRaycastTargets ? locationTarget : moveTargetFloat))
        {
            // Move
            if (actionType == ActionType.Move || actionType == ActionType.ActionOrMove)
            {
                var moveToNeighbor = false;
                if (FootprintTileState.TryGetFootprintsOnLocation(targetFloat.ParentSmallTile, out var footprints))
                {
                    moveToNeighbor = footprints.Any(f => f.FootprintType == FootprintType.Hitbox);
                }
                ability = new AbilityMove(actionType == ActionType.Move ? moveTargetFloat : targetFloat, moveToNeighbor, wallDirection);
                AddAbilityIfEnabled(ability);
            }

            // Climb
            if (wallDirection.HasValue)
            {
                ability = new AbilityClimb(locationTarget.ParentLargeTile, wallDirection.Value);
                AddAbilityIfEnabled(ability);
            }
        }

        ability = new AbilityPlaceCargo(locationTarget);
        AddAbilityIfEnabled(ability);

        if (!hasRaycastTargets)
        {
            AddSelectedEntityAbilities(selectedEntityId, true);
            AddResourceAbilitiesOnTile(targetFloat, selectedEntityId);
            AddPlaceableAbilitiesOnTile(targetFloat, selectedEntityId);
            AddAllPlayersOnTileAbilities(targetFloat, selectedEntityId);
            AddAllDeployablesOnTileAbilities(targetFloat, selectedEntityId);
            AddAllDroppedInventoriesOnTileAbilities(targetFloat, selectedEntityId);
            AddBuildingAbilities(selectedEntityId);
            AddProjectSiteAbilities(targetFloat, ProjectSiteState.TryGet(selectedEntityId, out _) ? selectedEntityId : 0);
        }

        ability = new AbilityPavingRemove(locationTarget);
        AddAbilityIfEnabled(ability);

        ability = new AbilityPillarShapingRemove(locationTarget);
        AddAbilityIfEnabled(ability);

        // Cheat abilities, if cheats are enabled
        AddCheatAbilities(locationTarget, hasRaycastTargets ? 0 : selectedEntityId, includeEntity: !hasRaycastTargets);

        // Show Footprint & display+copy entityId
        if (!hasRaycastTargets) AddDebugAbilities(targetFloat, selectedEntityId);

        // Convert abilities to sorted actions and default priority
        var abilityEntries = AvailableAbilities
            .Select(abilityEntry =>
            {
                _abilitySources.TryGetValue(abilityEntry, out var source);
                return (ability: abilityEntry, entry: abilityEntry.ToContextual(), source.entityId, source.isGm);
            })
            .ToList();

        if (abilityEntries.Count > 0)
        {
            if (hasRaycastTargets)
            {
                // Stable ordering retains entity order, then authoring order, for equal priorities.
                abilityEntries = abilityEntries.OrderBy(a => a.isGm)
                    .ThenByDescending(a => Mathf.Abs(a.entry.priority)).ToList();
                var duplicateLabels = abilityEntries.Where(a => a.entityId != 0 && a.entry.isValid)
                    .GroupBy(a => (string)a.entry.label, StringComparer.Ordinal)
                    .Where(group => group.Select(a => a.entityId).Distinct().Skip(1).Any())
                    .Select(group => group.Key).ToHashSet(StringComparer.Ordinal);
                for (var i = 0; i < abilityEntries.Count; i++)
                {
                    var item = abilityEntries[i];
                    if (item.entityId == 0 || !item.entry.isValid || !duplicateLabels.Contains(item.entry.label)) continue;
                    item.entry.label = $"{{0}} ({{1}})|~{item.entry.label}|~{GetContextMenuEntityName(item.entityId)}";
                    abilityEntries[i] = item;
                }
            }
            else abilityEntries.Sort((a, b) =>
            {
                var targetedCompare = _targetedEntityAbilities.Contains(b.ability).CompareTo(_targetedEntityAbilities.Contains(a.ability));
                if (targetedCompare != 0)
                {
                    return targetedCompare;
                }

                return Mathf.Abs(b.entry.priority).CompareTo(Mathf.Abs(a.entry.priority));
            });

            var firstDefaultableAction = abilityEntries.FirstOrDefault(a => a.entry.priority >= 0 && (!hasRaycastTargets || !a.isGm));
            if (firstDefaultableAction.entry.isValid)
            {
                defaultAction = firstDefaultableAction.entry;
            }
        }

        var actions = abilityEntries.Select(a => a.entry).ToList();

        var hexTile = locationTarget.ParentLargeTile;
        var copyCoordinatesDisabled = hexTile.Dimension != Dimensions.OVERWORLD;

        var copyCoordinatesIndex = hasRaycastTargets ? abilityEntries.FindIndex(a => a.isGm) : -1;
        actions.Insert(copyCoordinatesIndex < 0 ? actions.Count : copyCoordinatesIndex, new ContextualEntry
        {
            label = "Copy Coordinates Hyperlink",
            action = () => Hyperlinks.CopyCoordHyperlink(hexTile),
            disabled = copyCoordinatesDisabled,
            tooltip = copyCoordinatesDisabled ? "Can't share interior coordinates" : "",
        });

        return actions;
    }

    // Context menus use click-time hits; misses retain the original hover/tile-based fallback.
    private List<(ulong entityId, FloatHexTile location, Vector3 hitPoint)> GetContextMenuTargets(out FloatHexTile? groundTarget)
    {
        var scene = MainSceneController.Shared;
        var ray = _camera.ScreenPointToRay(_positionOfLastTrigger);
        var groundHit = scene.Raycast(ray, out var ground);
        groundTarget = groundHit
            ? FloatHexTile.FromPosition(ground.HitPoint, Dimensions.CurrentDimensionId)
            : null;
        var distance = groundHit ? Mathf.Max(ground.DistanceToHit, ground.DistanceToHitSeabed) : MaxRaycastDistance;
        var targets = new List<(ulong entityId, FloatHexTile location, Vector3 hitPoint)>();

        foreach (var hit in scene.RaycastEntitiesForPlayerAction(ray, _collidersLayerMask, distance))
        {
            var entityId = hit.entity.EntityId;
            targets.Add((entityId, GetContextMenuEntityLocation(entityId, hit.hit.point), hit.hit.point));
        }

        if (targets.Count > 0)
        {
            _lastKnownRaycastResult = ground;
            _raycastInterceptedByCollider = true;
        }

        return targets;
    }

    private static FloatHexTile GetContextMenuEntityLocation(ulong entityId, Vector3 fallback)
    {
        if (LocationState.TryGet(entityId, out var location)) return (FloatHexTile)location.SmallHexTileCoordinates;
        if (MobileEntityState.TryGet(entityId, out var mobile)) return mobile.Location;
        return FloatHexTile.FromPosition(fallback, Dimensions.CurrentDimensionId);
    }

    private static string GetContextMenuEntityName(ulong entityId)
    {
        string name = null;
        if (ResourceState.TryGet(entityId, out var resource)) name = resource.Resource?.Name;
        else if (BuildingState.TryGet(entityId, out var building)) name = building.Description?.Name;
        else if (PlayerState.TryGet(entityId, out var player)) name = player.Username;
        else if (EnemyState.TryGet(entityId, out var enemy)) name = enemy.Description?.Name;
        else if (NpcState.TryGet(entityId, out var npc)) name = npc.Name;
        else if (DeployableStateV2.TryGet(entityId, out var deployable)) name = deployable.Description?.Name;
        else if (PlaceableState.TryGet(entityId, out var placeable)) name = placeable.Description?.Name;
        else if (ProjectSiteState.TryGet(entityId, out var projectSite)) name = projectSite.CurrentProject?.Name;
        else if (LootChestState.TryGet(entityId, out var chest)) name = LootChestDesc.Get(chest.LootChestId)?.Name;
        return string.IsNullOrWhiteSpace(name) ? $"Entity {{0}}|~{entityId}" : name;
    }

    private void AddSelectedEntityAbilities(ulong entityId, bool isTargetedEntityAbility = false)
    {
        if (entityId == 0) return;
        AddAbilityIfEnabled(new AbilityCompendium(entityId), isTargetedEntityAbility, entityId);
        foreach (var ability in AbilityDeployableMoveOffBounds.GenerateAllFromEntity(entityId))
        {
            AddAbilityIfEnabled(ability, isTargetedEntityAbility, entityId);
        }

        AddAbilityIfEnabled(new AbilityStageAttack(entityId), isTargetedEntityAbility, entityId);
        AddAbilityIfEnabled(new AbilityNpcTalk(entityId), isTargetedEntityAbility, entityId);
        AddAbilityIfEnabled(new AbilityOpenChest(entityId), isTargetedEntityAbility, entityId);
    }

    private void AddContextMenuEntityAbilities(ulong entityId, FloatHexTile location)
    {
        AddSelectedEntityAbilities(entityId);
        if (ResourceState.TryGet(entityId, out _)) AddResourceAbilities(entityId);
        AddPlaceableAbilities(entityId);
        var vem = MainSceneController.Shared.VisibleEntityManager;
        if (vem.Players.TryGetValue(entityId, out var player))
        {
            AddPlayerAbilities(player, deduplicateByTitle: false);
        }

        if (vem.Deployables.TryGetValue(entityId, out var deployable))
        {
            AddDeployableAbilities(deployable, includePassengers: false);
        }

        var buildingEntityId = NpcState.TryGet(entityId, out var npc) ? npc.BuildingEntityId : entityId;
        if (vem.DroppedInventories.ContainsKey(entityId)) AddAbilityIfEnabled(new AbilityOpenDroppedInventory(entityId), sourceEntityId: entityId);
        if (BuildingState.TryGet(buildingEntityId, out _)) AddBuildingAbilities(buildingEntityId);
        if (ProjectSiteState.TryGet(entityId, out _)) AddProjectSiteAbilities(location, entityId);
    }

    private void AddCheatAbilities(FloatHexTile targetFloat, ulong selectedEntityId, bool includeLocation = true, bool includeEntity = true)
    {
#if !BITCRAFT_PRODUCTION
        // if the player is not a GameMaster, we will hide all cheat related buttons
        if (CheatModes.IsGameMaster == false)
        {
            return;
        }

        AbilityBase[] abilities = new AbilityBase[]
        {
            new AbilityCheatPlaceBuilding(),
            new AbilityCheatPlaceFromCompendium(targetFloat),
            new AbilityCheatPave(),
            new AbilityCheatPillarShaping(),
            new AbilityCheatTerraformReset(targetFloat.ParentLargeTile),
            new AbilityCheatTerraformUp(targetFloat.ParentLargeTile),
            new AbilityCheatTerraformDown(targetFloat.ParentLargeTile),
            new AbilityCheatMoveBuilding(selectedEntityId, targetFloat),
            new AbilityCheatDeconstructBuilding(selectedEntityId),
            new AbilityCheatDespawnResource(selectedEntityId),
            new AbilityCheatDespawnEnemy(includeLocation ? TargetManager.TargetEntityId : selectedEntityId),
            new AbilityCheatRemovePaving(targetFloat),
            new AbilityCheatRemovePillarShaping(targetFloat.ParentSmallTile),
            new AbilityCheatShowBuilder(selectedEntityId),
        };

        foreach (var ability in abilities)
        {
            var entityAbility = ability is AbilityCheatMoveBuilding || ability is AbilityCheatDeconstructBuilding ||
                                ability is AbilityCheatDespawnResource || ability is AbilityCheatDespawnEnemy ||
                                ability is AbilityCheatShowBuilder;
            if (entityAbility ? !includeEntity : !includeLocation) continue;
            AddAbilityIfEnabled(ability, sourceEntityId: entityAbility ? selectedEntityId : 0, isGm: true);
        }
#endif
    }

    private void AddResourceAbilities(ulong entityId, bool isTargetedEntityAbility = false)
    {
        var abilities = new AbilityBase[]
        {
            new AbilityExtract(entityId),
            new AbilityClearOnClaim(entityId),
        };

        foreach (var ability in abilities)
        {
            AddAbilityIfEnabled(ability, isTargetedEntityAbility, entityId);
        }
    }

    private void AddResourceAbilitiesOnTile(FloatHexTile target, ulong selectedEntityId)
    {
        if (selectedEntityId != 0 && ResourceState.TryGet(selectedEntityId, out _))
        {
            AddResourceAbilities(selectedEntityId, true);
        }
        else if (ResourceState.TryGetComponentAtLocation(target.ParentSmallTile, out var resource))
        {
            AddResourceAbilities(resource.EntityId, resource.EntityId == selectedEntityId);
        }
    }

    private void AddPlaceableAbilities(ulong entityId, bool isTargetedEntityAbility = false)
    {
        if (!PlaceableState.TryGet(entityId, out var placeable))
        {
            return;
        }

        foreach (var interaction in PlaceableInteractionDesc.GetByPlaceable(placeable.PlaceableId))
        {
            AddAbilityIfEnabled(new AbilityPlaceableInteract(entityId, interaction), isTargetedEntityAbility, entityId);
        }
    }

    private void AddPlaceableAbilitiesOnTile(FloatHexTile target, ulong selectedEntityId)
    {
        var placeables = LocationState.EntityIdsOnTile(target.ParentSmallTile)
            .Where(entityId => PlaceableState.TryGet(entityId, out var placeable) && PlaceableState.IsVisibleToLocalPlayer(placeable))
            .OrderByDescending(entityId => PlaceableState.Get(entityId).OwnerEntityId == Player.LocalEntityId)
            .ToList();

        foreach (var placeableEntityId in placeables)
        {
            AddPlaceableAbilities(placeableEntityId, placeableEntityId == selectedEntityId);
        }
    }

    #region Deployable

    private void AddAllDeployablesOnTileAbilities(FloatHexTile target, ulong selectedEntityId)
    {
        var vem = MainSceneController.Shared.VisibleEntityManager;
        var deployables = vem.DeployablesOn(target.ParentSmallTile).OrderBy(a => a.State.EntityId == selectedEntityId).ThenBy(a => a.State.OwnerId == Player.LocalEntityId).ToList();

        // TODO -> Do we need to check cursorOnSideOfCliff?
        // if (!cursorOnSideOfCliff || MouseHover.HasHoveredEntity)
        foreach (var deployableAtTarget in deployables)
        {
            if (vem.Deployables.TryGetValue(deployableAtTarget.EntityId, out var deployableEntity))
            {
                AddDeployableAbilities(deployableEntity, deployableAtTarget.EntityId == selectedEntityId);
            }
        }
    }

    private void AddDeployableAbilities(DeployableEntity deployable, bool isTargetedEntityAbility = false, bool includePassengers = true)
    {
        var vem = MainSceneController.Shared.VisibleEntityManager;
        bool isPassenger = Player.Local.IsPassenger;
        var desc = DeployableDesc.Get(deployable.State.DeployableDescriptionId);

        var abilities = new AbilityBase[]
        {
            new AbilityDeployableDismount(deployable.EntityId),
            new AbilityDeployableMount(deployable.EntityId),
            new AbilityDeployableToggleAutoFollow(deployable.EntityId),
            new AbilityDeployableOpenSiege(deployable.EntityId),
            new AbilityDeployableOpenStorage(deployable.EntityId),
            new AbilityDeployableStore(deployable.EntityId),
            new AbilityDeployableMoveOffClaim(deployable.EntityId),
        };

        // TODO -> Do we need to check cursorOnSideOfCliff?
        // if (!cursorOnSideOfCliff || MouseHover.HasHoveredEntity)

        foreach (var ability in abilities)
        {
            AddAbilityIfEnabled(ability, isTargetedEntityAbility, deployable.EntityId);
        }

        if (!includePassengers) return;
        foreach (var playerId in deployable.DriverAndPassengers)
        {
            if (playerId != Player.LocalEntityId && vem.Players.TryGetValue(playerId, out var player))
            {
                AddPlayerAbilities(player);
            }
        }
    }

    #endregion

    #region Buildings

    private static void AddBuildingActions(SmallHexTile target, BuildingState building,
        List<ContextualEntry> actions, ref ContextualEntry defaultAction, ref ulong selectedEntityId,
        ref bool moveToNeighbor)
    {
        selectedEntityId = building.EntityId;

        var canInteractWithBuilding = ClaimState.CanInteractWithBuilding(building, ClaimPermission.Usage);
        var canDestroyBuilding = ClaimState.CanInteractWithBuilding(building, ClaimPermission.Build);

        if (actions.Count > 0 && !actions[0].disabled)
        {
            defaultAction = actions[0];
        }

        moveToNeighbor = building.Footprint(GameState.Coordinates(building.EntityId))
            .Any((a) => a.Item2 == FootprintType.Hitbox);

        var claim = ClaimState.Get(building.ClaimEntityId);
        var currentHousing = PlayerHousingState.Current;
        if (currentHousing != null)
        {
            AddPlayerHousingActions(currentHousing, building, actions);
        }
    }

    private static void AddPlayerHousingActions(PlayerHousingState playerHousing, BuildingState building, List<ContextualEntry> actions)
    {
        var buildingLocation = GameState.Coordinates(building.EntityId);

        var permission = PermissionState.GetPermissionForEntity(building.EntityId, 0) ?? Permission.OverrideNoAccess;
        var canMove = permission != Permission.OverrideNoAccess && permission >= Permission.Build;
        var canDeconstruct = permission != Permission.OverrideNoAccess && permission >= Permission.Build;

        if (building.Description.HasCategory(BuildingCategory.Portal) && buildingLocation.Dimension != Dimensions.OVERWORLD)
        {
            return;
        }

        actions.Add(new ContextualEntry
        {
            label = "Move Building",
            action = () =>
            {
                ConstructionController.EnterMoveBuildingMode(buildingLocation, building.EntityId);
            },
            tooltip = canMove ? "" : "You don't have permission to move this building",
            disabled = !canMove
        });

        actions.Add(new ContextualEntry
        {
            label = "Deconstruct",
            action = () =>
            {
                if (canDeconstruct)
                {
                    LocalPlayerAction.Deconstruct(building);
                }
            },
            tooltip = canDeconstruct ? "" : "You don't have permission to deconstruct this building",
            disabled = !canDeconstruct
        });
    }

    #endregion

    private void AddAllDroppedInventoriesOnTileAbilities(FloatHexTile target, ulong selectedEntityId)
    {
        var vem = MainSceneController.Shared.VisibleEntityManager;
        var droppedInventories = vem.DroppedInventoriesOn(target.ParentSmallTile).OrderBy(a => a.EntityId == selectedEntityId).ThenBy(a => a.IsOwner()).ToList();

        foreach (var droppedInventory in droppedInventories)
        {
            var ability = new AbilityOpenDroppedInventory(droppedInventory.EntityId);
            AddAbilityIfEnabled(ability, droppedInventory.EntityId == selectedEntityId, droppedInventory.EntityId);
        }
    }


    // TODO - Deprecate once elevators are tested with the AbilityClimb
    public static bool IsClimbActionAvailable(FloatHexTile playerPosition, LargeHexTile tileToClimb,
        HexDirection sideToClimb, out int elevationDelta, out LargeHexTile startLargeTile, out LargeHexTile destinationLargeTile,
        out SmallHexTile? blockedTile)
    {
        blockedTile = null;
        var playerLargeTile = playerPosition.ParentLargeTile;

        var tileA = tileToClimb.CenterTile.Neighbor(sideToClimb);
        var tileB = tileA.Neighbor(sideToClimb);
        var tileALarge = tileToClimb;
        var tileBLarge = tileALarge.Neighbor(sideToClimb);

        // We have to be standing on one of the two large tiles that the cliff separates.
        var startTile = playerPosition.ParentSmallTile;
        startLargeTile = playerLargeTile;
        SmallHexTile destinationTile;
        if (tileALarge == playerLargeTile)
        {
            destinationTile = tileB;
            destinationLargeTile = tileBLarge;
        }
        else if (tileBLarge == playerLargeTile)
        {
            destinationTile = tileA;
            destinationLargeTile = tileALarge;
        }
        else
        {
            startLargeTile = tileALarge;
            destinationLargeTile = tileBLarge;
            elevationDelta = 0;
            return false;
        }

        var startElevation = TerrainChunks.PlayerSurfaceElevationInt(startLargeTile);
        var targetElevation = TerrainChunks.PlayerSurfaceElevationInt(destinationLargeTile);

        if (TerrainChunks.IsCellSubmerged(startLargeTile) &&
            TerrainChunks.IsCellSubmerged(destinationLargeTile))
        {
            elevationDelta = 0;
            return false;
        }

        elevationDelta = targetElevation - startElevation;

        if (!ClimbController.ShouldClimb(elevationDelta))
        {
            return false;
        }

        if (FootprintTileState.TryGetFootprintsOnLocation(startTile, out var startFootprints))
        {
            foreach (var footprint in startFootprints)
            {
                if (footprint.FootprintType == FootprintType.Hitbox)
                {
                    blockedTile = startTile;
                    return false;
                }
            }
        }

        if (FootprintTileState.TryGetFootprintsOnLocation(destinationTile, out var destFootprints))
        {
            foreach (var footprint in destFootprints)
            {
                if (footprint.FootprintType == FootprintType.Hitbox)
                {
                    blockedTile = destinationTile;
                    return false;
                }
            }
        }

        return true;
    }

    private void AddBuildingAbilities(ulong selectedEntityId)
    {
        var abilities = new List<AbilityBase>();
        if (BuildingState.TryGet(selectedEntityId, out var building))
        {
            for (int i = 0; i < building.Description.Actions.Count; i++)
            {
                abilities.Add(new AbilityBuildingUse(selectedEntityId, i));
            }

            foreach (var furnitureEmote in FurnitureEmoteDesc.Enumerator)
            {
                abilities.Add(new AbilityFurnitureEmote(selectedEntityId, furnitureEmote));
            }
        }

        var defaultAbilities = new AbilityBase[]
        {
            new AbilityBuildingActivateBuff(selectedEntityId),
            new AbilityBuildingSetHome(selectedEntityId),
            new AbilityBuildingOpenMoveUI(selectedEntityId),
            new AbilityBuildingCollectCrafts(selectedEntityId),
            new AbilityBuildingDeconstruct(selectedEntityId),
            new AbilityBuildingRepair(selectedEntityId),
            // new AbilityBuildingUpgrade(selectedEntityId),
            new AbilityBuildingReportName(selectedEntityId),
            new AbilityWatchtowerMarkForSiege(selectedEntityId),
            new AbilityWatchtowerStartSiege(selectedEntityId)
        };
        abilities.AddRange(defaultAbilities);

        foreach (var ability in abilities)
        {
            AddAbilityIfEnabled(ability, selectedEntityId != 0, selectedEntityId);
        }
    }


    private void AddProjectSiteAbilities(FloatHexTile target, ulong entityId = 0)
    {
        var abilities = new AbilityBase[]
        {
            new AbilityProjectSiteOpenUI(target, entityId),
            new AbilityProjectSiteDeconstruct(target, entityId)
        };

        foreach (var ability in abilities)
        {
            AddAbilityIfEnabled(ability, sourceEntityId: entityId);
        }
    }

    private void AddAllPlayersOnTileAbilities(FloatHexTile target, ulong selectedEntityId)
    {
        var vem = MainSceneController.Shared.VisibleEntityManager;
        var players = vem.PlayersOn(target.ParentSmallTile).OrderBy(a => a.State.EntityId == selectedEntityId).ThenBy(a => a.State.EntityId == Player.LocalEntityId).ToList();

        // TODO -> Do we need to check cursorOnSideOfCliff?
        // if (!cursorOnSideOfCliff || MouseHover.HasHoveredEntity)
        foreach (var player in players)
        {
            if (vem.Players.TryGetValue(player.EntityId, out var playerEntity))
            {
                AddPlayerAbilities(playerEntity, player.EntityId == selectedEntityId);
            }
        }
    }

    private void AddPlayerAbilities(Player player, bool isTargetedEntityAbility = false, bool deduplicateByTitle = true)
    {
        // Early dismissal
        if (player == null)
        {
            return;
        }

        var abilities = new AbilityBase[]
        {
            new AbilityPlayerOpenTrade(player.EntityId),
            new AbilityPlayerAddFriend(player.EntityId),
            new AbilityPlayerWhisper(player.EntityId),
            new AbilityPlayerDuel(player.EntityId),
            new AbilityPlayerMute(player.EntityId),
            new AbilityPlayerUnmute(player.EntityId),
            new AbilityPlayerReport(player.EntityId),
        };

        foreach (var ability in abilities)
        {
            if (deduplicateByTitle && AvailableAbilities.FirstOrDefault(a => a.Title == ability.Title) != null)
            {
                // Ability was already added from either deployable or players on tile
                continue;
            }

            AddAbilityIfEnabled(ability, isTargetedEntityAbility, player.EntityId);
        }
    }

    private static void AddBuildAction(SmallHexTile target, List<ContextualEntry> actions)
    {
        if (!Player.Local.State.CanBuild())
        {
            return;
        }

        if (BuildingState.GetBuildingState(target, true) != null)
        {
            return;
        }

        if (ProjectSiteState.GetProjectSiteAt(target) != null) //TODO replace this with footprints once those are ported to GameState 2.0
        {
            return;
        }

        if (TerrainChunks.IsCellSubmergedOrPartiallySubmerged(target))
        {
            return;
        }

        var deposit = ResourceState.GetComponentAtLocation(target);
        if (deposit != null)
        {
            if (FootprintTileState.IsHitbox(target))
            {
                return;
            }
        }

        if (Dimensions.CurrentDimension.DimensionType == DimensionType.AncientRuin || Dimensions.CurrentDimension.DimensionType == DimensionType.Dungeon)
        {
            return;
        }

        actions.Add(new ContextualEntry
        {
            label = "Build",
            action = () => ConstructionController.EnterConstructionMode(),
            disabled = false,
        });
    }

    private void AddDebugAbilities(FloatHexTile target, ulong selectedEntityId, bool entityOnly = false)
    {
#if !BITCRAFT_PRODUCTION

        AbilityBase ability;
        var vem = MainSceneController.Shared.VisibleEntityManager;

        foreach (var deployable in vem.DeployablesOn(target.ParentSmallTile).Where(entity => !entityOnly || entity.EntityId == selectedEntityId))
        {
            ability = new AbilityDebugCopyEntityId($"Deployable {{0}}|~{deployable.Description.Name}", deployable.EntityId);
            AddAbilityIfEnabled(ability, sourceEntityId: deployable.EntityId, isGm: true);
        }

        if (ResourceState.TryGet(selectedEntityId, out var resource))
        {
            ability = new AbilityDebugCopyEntityId($"Resource {{0}}|~{resource.Resource.Name}", selectedEntityId);
            AddAbilityIfEnabled(ability, sourceEntityId: selectedEntityId, isGm: true);
            ability = new AbilityDebugShowFootprint(selectedEntityId);
            AddAbilityIfEnabled(ability, sourceEntityId: selectedEntityId, isGm: true);
        }

        foreach (var player in MainSceneController.Shared.VisibleEntityManager.PlayersOn(target.ParentSmallTile).Where(entity => !entityOnly || entity.EntityId == selectedEntityId))
        {
            ability = new AbilityDebugCopyEntityId($"Player {{0}}|~{player.State.Username}", player.EntityId);
            AddAbilityIfEnabled(ability, sourceEntityId: player.EntityId, isGm: true);
        }

        foreach (var enemy in MainSceneController.Shared.VisibleEntityManager.EnemiesOn(target.ParentSmallTile).Where(entity => !entityOnly || entity.EntityId == selectedEntityId))
        {
            ability = new AbilityDebugCopyEntityId($"Enemy {{0}}|~{EnemyDesc.Get(enemy.State.EnemyType).Name}", enemy.EntityId);
            AddAbilityIfEnabled(ability, sourceEntityId: enemy.EntityId, isGm: true);
        }

        var building = BuildingState.Get(selectedEntityId);
        if (building != null)
        {
            ability = new AbilityDebugCopyEntityId($"Building {{0}}|~{building.Description.Name}", selectedEntityId);
            AddAbilityIfEnabled(ability, sourceEntityId: selectedEntityId, isGm: true);
            ability = new AbilityDebugShowFootprint(selectedEntityId);
            AddAbilityIfEnabled(ability, sourceEntityId: selectedEntityId, isGm: true);
        }

        var projectSite = ProjectSiteState.GetProjectSiteAt(target.ParentSmallTile);
        if (projectSite != null && (!entityOnly || projectSite.EntityId == selectedEntityId))
        {
            ability = new AbilityDebugCopyEntityId($"Project Site {{0}}|~{projectSite.CurrentProject?.Name}", projectSite.EntityId);
            AddAbilityIfEnabled(ability, sourceEntityId: projectSite.EntityId, isGm: true);
        }

        if (PlaceableState.TryGet(selectedEntityId, out var placeable))
        {
            ability = new AbilityDebugCopyEntityId($"Placeable {{0}}|~{placeable.Description.Name}", selectedEntityId);
            AddAbilityIfEnabled(ability, sourceEntityId: selectedEntityId, isGm: true);
        }
#endif
    }

    #endregion
}