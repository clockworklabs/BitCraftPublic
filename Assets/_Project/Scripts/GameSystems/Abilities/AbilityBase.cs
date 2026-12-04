using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using RishUI;
using System;
using System.Collections.Generic;
using System.Linq;
using static BitCraft.UI.Randy.GameAction;

public abstract partial class AbilityBase
{
    public static Action<AbilityBase> OnExecuted;

    /// <summary>
    /// Callback to force the refresh/recalculation of the contextual menu action
    /// </summary>
    public Action OnUpdated;

    /// <summary>
    /// Invoke this to force a UI refresh of the ability button
    /// </summary>
    protected Action RefreshUI = null;

    /// <summary>
    /// The string to use in contextual action
    /// </summary>
    public abstract string Title { get; }


    /// <summary>
    /// Normally the character moves to the action range then evaluates. Overriding this to true
    /// allows to evaluate before attempting the pathfinding.
    /// </summary>
    protected virtual bool EvaluateBeforePathfinding => false;
    /// <summary>
    /// Pathfinding is triggered if player is over [ActivationRange] tiles away from [Target]
    /// </summary>
    /// <returns></returns>
    protected virtual float ActivationRange => float.MaxValue;

    private static FloatHexTile LocalFloatCoordinates => Player.Local.Deployable != null ? Player.Local.Deployable.LocalFloatCoordinates : Player.Local.LocalFloatCoordinates;

    /// <summary>
    /// Returns the world tile target of the entity, required for pathfinding detection /
    /// </summary>
    /// <returns></returns>
    protected virtual FloatHexTile Target => throw new ArgumentException("Attempting to Pathfinding without Target tile");

    public FloatHexTile TargetFloatTile => Target;

    /// <summary>
    /// Returns true if this action 
    /// </summary>
    /// <param name="serverType">AbilityType with matching arguments</param>   
    /// <param name="spriteAsset">Asset path for the GameAction if it doesn't use an Icon asset</param>
    /// <param name="iconAsset">Asset path for the GameAction if it doesn't use a Sprite asset</param>
    /// <param name="actionIconAsset">Asset path for the top-left badge-like mini icon</param>
    /// <param name="quantity">quantity to display on the game action, 0 for none</param>
    /// <returns></returns>
    public virtual void ActionBarData(out AbilityType abilityType, out string spriteAsset, out string iconAsset, out string actionIconAsset, out int quantity)
    {
        throw new Exception($"Action Bar data has not been defined for {this}");
    }


    public virtual Element ActionButtonContent(VisualState visualState, bool active, float cooldown)
    {
        return Element.Null;
    }

    /// <summary>
    /// Register to any database event that would end up changing the appearance of the action bar button.
    /// Be sure to call base.RegisterUICallbacks(refresh) from the overridden function.
    /// </summary>
    /// <param name="refresh">Action calling the Setup() function in ActionPocket.cs</param>
    public virtual void RegisterUICallbacks(Action refresh)
    {
        RefreshUI = refresh;
    }

    /// <summary>
    /// Unregister database events related to the action bar button appearance
    /// Be sure to call base.UnregisterUICallbacks(refresh) from the overridden function.
    /// </summary>
    public virtual void UnregisterUICallbacks()
    {
        RefreshUI = null;
    }


    /// <summary>
    /// Whether an action is available/known to the player. A disabled action will not show up in the context menus.
    /// </summary>
    /// <returns></returns>
    public virtual bool IsEnabled()
    {
        return true;
    }

    /// <summary>
    /// Whether an action can be executed or not (in which case errorMessage contains the issue)
    /// </summary>
    /// <param name="errorMessage"></param>
    /// <returns></returns>
    public abstract bool Evaluate(out string errorMessage);

    /// <summary>
    /// Whether pathfinding toward the action target is currently allowed. By default, this uses
    /// the same requirements as executing the action, but actions may omit execution-readiness
    /// checks such as cooldowns while still validating the target and equipment.
    /// </summary>
    protected virtual bool EvaluateForPathfinding(out string errorMessage)
    {
        return Evaluate(out errorMessage);
    }

    /// <summary>
    /// Runs the action if evaluated successfully, if not errorMessage contains the issue.
    /// </summary>
    /// <param name="errorMessage"></param>
    /// <returns></returns>
    public virtual bool TryExecute(out string errorMessage, bool isAutomatic = false)
    {
        // TODO - no longer returns a bool and error message.
        // Option to display or not the error message.

        if (EvaluateBeforePathfinding && !EvaluateForPathfinding(out var preErrorMessage))
        {
            errorMessage = preErrorMessage;
            return false;
        }


        // Delayed action - always pathfind, then evaluate
        if (Pathfind(() =>
        {
            if (Evaluate(out var errorMessage))
            {
                Execute();
            }
            else
            {
                UIState.ShowBannerNotification(errorMessage, NotificationSeverity.ActionDenied);
            }
        }))
        {
            errorMessage = "";
            return true;
        }

        // Immediate action, no pathfinding.
        if (!Evaluate(out errorMessage))
        {
            return false;
        }

        Execute();
        return true;
    }

    /// <summary>
    /// Runs the action if evaluated successfully, if not errorMessage contains the issue.
    /// </summary>
    /// <param name="errorMessage"></param>
    /// <returns></returns>
    public bool TryExecuteNoPathfinding(out string errorMessage)
    {
        if (!Evaluate(out errorMessage))
        {
            return false;
        }

        if (Target.DistanceTo(LocalFloatCoordinates) > ActivationRange)
        {
            errorMessage = "Too far";
            return false;
        }

        Execute();
        return true;
    }


    /// <summary>
    /// Action execution called by TryExecute() if no error is returned 
    /// </summary>
    protected abstract void Execute();

    /// <summary>
    /// Register to events updating the ability state
    /// </summary>
    public virtual void RegisterEvents() { }

    /// <summary>
    /// Unregister from events updating the ability state
    /// </summary>
    public virtual void UnregisterEvents() { }

    /// <summary>
    /// Create a contextual entry for either the pocket or the world contextual menu
    /// </summary>
    /// <param name="interruptMove">Triggering the action will stop the player's movement</param>
    /// <param name="showErrorBanner">Failing the action will display an error</param>
    /// <param name="priority">For sorting (by absolute value) in the world contextual menu as well as selecting the default action [highest priority]. Use negative values for non-defaultable actions.</param>
    /// <returns></returns>
    protected virtual ContextualEntry CreateContextual(bool interruptMove = false, bool showErrorBanner = false, int priority = -1)
    {
        var valid = Evaluate(out var errorMessage);
        return new ContextualEntry
        {
            label = Title,
            action = () =>
            {
                if (TryExecute(out var error))
                {
                    if (interruptMove)
                    {
                        PlayerActionController.Shared.CancelMoveInstant();
                    }
                }
                else
                {
                    if (showErrorBanner)
                    {
                        UIState.ShowBannerNotification(error, NotificationSeverity.ActionDenied);
                    }
                }
            },
            disabled = !valid,
            tooltip = errorMessage,
            priority = priority,
        };
    }

    /// <summary>
    /// Public facing
    /// </summary>
    /// <returns></returns>
    public virtual ContextualEntry ToContextual()
    {
        return CreateContextual();
    }

    /// <summary>
    /// Pathfinding function called when trying to execute an action. If not overriden:
    /// - if the target is further than [ActivationRange], pathfinding happens then the action is attempted.
    /// - if the target is closer or equal to [ActivationRange], pathfinding does not happen and action is attempted immediately
    /// </summary>
    /// <param name="atDestination">Action to call when reaching destination</param>
    /// <returns>
    /// Returns whether the pathfinding happens (true) or not (false - in which case the action is attempted immediately)
    /// </returns>
    protected virtual bool Pathfind(Action atDestination)
    {
        var deployableRadius = Player.Local.Deployable?.Description.Radius ?? 0f;
        if (ActivationRange == float.MaxValue || Player.Local.FloatCoordinates.DistanceTo(Target) <= ActivationRange + deployableRadius/* + 0.5f*/)
        {
            return false;
        }

        if (Player.Local.Deployable != null)
        {
            if (Player.Local.IsPassenger)
            {
                return false;
            }
            Player.Local.Deployable.StopMove();
            var desc = Player.Local.Deployable.Description;
            DeployablePathfinding(atDestination, desc.Radius, desc.MovementType);
        }
        else
        {
            PlayerPathfinding(atDestination);
        }
        return true;
    }

    /// <summary>
    /// This is to be called from the overridden Pathfind() function if the player needs to stop adjacent to any of the footprints specified.
    /// </summary>
    /// <param name="footprints">Possible targets for pathfiding</param>
    /// <param name="atDestination">Called at the end of the pathfinding</param>
    /// <returns>
    /// The function will return false if the player is already adjacent to any specified footprint, in which case the ability will be evaluated right away
    /// The function will return true if pathfinding needs to happen
    /// </returns>
    protected bool PathfindToFootprints(List<(SmallHexTile, FootprintType)> footprints, Action atDestination)
    {
        var targets = footprints.Where((a) => a.Item2 == FootprintType.Hitbox | a.Item2 == FootprintType.Walkable | a.Item2 == FootprintType.Platform) //Walkable == hitbox for project sites
                    .Select((a) => a.Item1)
                    .ToHashSet();
        var playerCoord = Player.Local.Deployable?.LocalFloatCoordinates.ParentSmallTile ?? Player.Local.SmallHexTileCoordinates;
        if (targets.Any(h => h.DistanceTo(playerCoord) < 1))
        {
            // Adjacent to a target footprint tile
            return false;
        }

        if (Player.Local.Deployable == null)
        {
            LocalPlayerAction.FollowPathToOneOfNeighbors(targets, targets, () =>
            {
                atDestination?.Invoke();
            });
        }
        else
        {
            var path = WorldPathFinder.ShortestPathToOneOfNeighbors(Player.Local.Deployable.LocalFloatCoordinates, targets.First(), targets);
            LocalPlayerAction.FollowDeployablePath(path, atDestination);
        }
        return true;
    }

    /// <summary>
    /// Used by the default Pathfinding() function if the player is not mounting a deployable
    /// </summary>
    /// <param name="atDestination">Called at the end of the pathfinding</param>
    protected virtual void PlayerPathfinding(Action atDestination)
    {
        if (ActivationRange == 0)
        {
            if (!LocalPlayerAction.FollowPathTo(Target, atDestination))
            {
                atDestination?.Invoke();
            }
            return;
        }
        var path = WorldPathFinder.ShortestPathToNeighbor(LocalFloatCoordinates, Target.ParentSmallTile, distanceFromTarget: ActivationRange);
        LocalPlayerAction.FollowPath(path, atDestination);
    }


    /// <summary>
    /// Used by the default Pathfinding() function if the player is mounting a deployable
    /// </summary>
    /// <param name="atDestination">Called at the end of the pathfinding</param>
    /// <param name="deployableRadius">Deployable radius used in pathfinding and activation</param>
    /// <param name="deployableMovementType">Nautical or Ground pathfinding</param>
    protected virtual void DeployablePathfinding(Action atDestination, float deployableRadius, MovementType deployableMovementType)
    {
        if (ActivationRange == 0)
        {
            if (!LocalPlayerAction.FollowDeployablePathTo(Target, deployableMovementType, atDestination))
            {
                atDestination?.Invoke();
            }
            return;
        }

        var path = deployableMovementType == MovementType.Water ?
            WorldPathFinder.ShortestNauticalPathToRange(LocalFloatCoordinates, Target.ParentSmallTile, new HashSet<SmallHexTile>() { Target.ParentSmallTile }, distanceFromTarget: ActivationRange) :
            WorldPathFinder.ShortestPathToNeighbor(LocalFloatCoordinates, Target.ParentSmallTile, distanceFromTarget: ActivationRange);
        LocalPlayerAction.FollowPath(path, atDestination);
    }

}