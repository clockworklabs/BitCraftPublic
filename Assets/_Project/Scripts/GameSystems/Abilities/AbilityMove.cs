using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using System;
using System.Linq;

public class AbilityMove : AbilityBase
{
    public override string Title => "Move"; // This is never displayed

    protected FloatHexTile _target;
    protected override FloatHexTile Target => _target;

    private bool MoveToNeighbor { get; set; }

    protected override float ActivationRange => -100f; // Always do the pathfinding unless there's no position delta. Negative value to overrule the deployable radius.

    public AbilityMove(FloatHexTile target, bool moveToNeighbor, HexDirection? wallDirection = null)
    {
        _target = CalculateMoveTargetForWallClick(target, wallDirection);
        MoveToNeighbor = moveToNeighbor;
    }

    public override bool IsEnabled()
    {

        // TODO: onboarding check?

        if (Player.Local.IsPassenger)
        {
            // Passengers can't move
            return false;
        }

        return true;
    }

    public override bool Evaluate(out string errorMessage)
    {
        errorMessage = "";
        return true;
    }

    protected override void Execute()
    {
        // Move is all about pathfinding to destination, which is handled below.
    }

    private static FloatHexTile CalculateMoveTargetForWallClick(FloatHexTile ogTarget, HexDirection? wallDirection)
    {
        if (!wallDirection.HasValue)
        {
            return ogTarget;
        }

        //Move target away from wall
        FloatHexTile r = ogTarget;
        var directionNormal = HexMetrics.VertDirectionMultipliers2D[(int)wallDirection.Value];
        var v = ogTarget.ToCenterPositionVector2();
        v += directionNormal * HexMetrics.InnerRadius;
        r = FloatHexTile.FromPosition(v, ogTarget.Dimension);
        return r;
    }

    public override ContextualEntry ToContextual()
    {
        var action = CreateContextual(priority: 0);
        action.isHidden = true;
        return action;
    }

    protected override void DeployablePathfinding(Action atDestination, float deployableRadius, MovementType deployableMovementType)
    {
        LocalPlayerAction.InitiateMoveCallback(Target);

        bool pathFound;
        var npc = MainSceneController.Shared.VisibleEntityManager.NpcOn(Target.ParentSmallTile);
        if (npc != null)
        {
            pathFound = LocalPlayerAction.FollowDeployablePathToNpc(Target, npc);
            if (pathFound)
            {
                PlayerActionController.Shared.HighlightCell(Target);
            }
        }
        else if (MoveToNeighbor)
        {
            // Note: this shouldn't happen with deployable movement?
            var movementType = Player.Local.Deployable.Description.MovementType;
            pathFound = LocalPlayerAction.FollowDeployablePathTo(Target, movementType, out var reachedTarget) && reachedTarget;
            if (pathFound && LocalPlayerAction.Path.Count > 0)
            {
                PlayerActionController.Shared.HighlightCell(LocalPlayerAction.Path.Last().Position);
            }
        }
        else
        {
            var movementType = Player.Local.Deployable.Description.MovementType;
            pathFound = LocalPlayerAction.FollowDeployablePathTo(Target, movementType, out var reachedTarget) && reachedTarget;
            if (pathFound)
            {
                PlayerActionController.Shared.HighlightCell(Target);
            }
        }
        // Execute doesn't do anything, pathfinding is the goal of this action 
        atDestination?.Invoke();
    }

    protected override void PlayerPathfinding(Action atDestination)
    {
        LocalPlayerAction.InitiateMoveCallback(Target);

        bool pathFound;
        var npc = MainSceneController.Shared.VisibleEntityManager.NpcOn(Target.ParentSmallTile);
        if (npc != null)
        {
            pathFound = LocalPlayerAction.FollowPathToNpc(Target, npc);
            if (pathFound)
            {
                PlayerActionController.Shared.HighlightCell(Target);
            }
        }
        else if (MoveToNeighbor)
        {
            pathFound = LocalPlayerAction.FollowPathToNeighbor(Target.ParentSmallTile);
            if (pathFound && LocalPlayerAction.Path.Count > 0)
            {
                PlayerActionController.Shared.HighlightCell(LocalPlayerAction.Path.Last().Position);
            }
        }
        else
        {
            pathFound = LocalPlayerAction.FollowPathTo(Target);
            if (pathFound)
            {
                PlayerActionController.Shared.HighlightCell(Target);
            }
        }
        // Execute doesn't do anything, pathfinding is the goal of this action 
        atDestination?.Invoke();
    }
}