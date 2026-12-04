using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using System;

public class AbilityPillarShapingRemove : AbilityBase
{
    public override string Title => $"Remove Pillar Shaping";

    private FloatHexTile _target;
    protected override FloatHexTile Target => _target;

    protected override float ActivationRange => 2f;

    public AbilityPillarShapingRemove(FloatHexTile target)
    {
        _target = target;
    }

    public override bool IsEnabled()
    {
        if (Player.Local.Deployable != null)
        {
            // No pillar shaping in a deployable
            return false;
        }

        if (!PillarShapingState.HasElementAtLocation(Target.ParentLargeTile))
        {
            // No pillar shaping there
            return false;
        }

        return true;
    }

    public override bool Evaluate(out string errorMessage)
    {
        // Exceptionally, we want the error messages for the !enabled because those operations can still be
        // selected from the build UI even if they are not available.
        if (Player.Local.Deployable != null)
        {
            // No paving in a deployable
            errorMessage = "You cannot remove pillar decoration from a deployable";
            return false;
        }

        if (!PillarShapingState.HasElementAtLocation(Target.ParentLargeTile))
        {
            // No paving there
            errorMessage = "There is no pillar decoration at this location";
            return false;
        }

        var canInteract = ClaimState.CanInteractWithTile(Target.ParentSmallTile, ClaimPermission.Build);
        if (!canInteract)
        {
            errorMessage = $"You require build permission to remove pillar decoration on a claim";
            return false;
        }

        if (Player.Local.InCombat)
        {
            errorMessage = "Cannot remove pillar decoration when fighting";
            return false;
        }

        errorMessage = "";
        return true;
    }

    protected override void Execute()
    {
        RequestManager.Shared.DestroyPillar(Target.ParentLargeTile);
    }

    protected override void PlayerPathfinding(Action atDestination)
    {
        var path = WorldPathFinder.ShortestPathToNeighbor(Player.Local.LocalFloatCoordinates, Target.ParentSmallTile, distanceFromTarget: ActivationRange, maxCliffHeight: 100);
        LocalPlayerAction.FollowPath(path, atDestination);
    }

    public override ContextualEntry ToContextual()
    {
        return CreateContextual(interruptMove: true, showErrorBanner: true, priority: -300);
    }
}