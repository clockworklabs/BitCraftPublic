using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using System.Security.Claims;

public class AbilityClearOnClaim : AbilityBase
{
    public override string Title => "Clear Resource";
    protected override float ActivationRange => Recipe.Range;

    protected FloatHexTile _target;
    protected override FloatHexTile Target => _target;

    private ulong ResourceEntityId { get; set; }
    private ResourceState ResourceState => ResourceState.Get(ResourceEntityId);
    private ExtractionRecipeDesc Recipe => ExtractionRecipeDesc.GetRecipeFromResource(ResourceState?.ResourceId ?? 0);

    public AbilityClearOnClaim(ulong resourceEntityId)
    {
        ResourceEntityId = resourceEntityId;
        _target = (FloatHexTile)LocationState.Get(ResourceEntityId).SmallHexTileCoordinates;
    }

    public override bool IsEnabled()
    {
        if (ResourceState == null || ResourceHealthState.GetHealth(ResourceEntityId) <= 0)
        {
            // Not a resource, or depleted resource
            return false;
        }

        var claim = ClaimState.GetClaimDescOnTile(Target.ParentSmallTile);
        if (claim == null || claim.GetMemberEntry(Player.LocalEntityId) == null)
        {
            // This command can only be used on a claim you're part of.
            return false;
        }

        return true;
    }

    public override bool Evaluate(out string errorMessage)
    {
        if (!IsEnabled())
        {
            errorMessage = "You can't do that";
            return false;
        }

        if (Player.Local.IsSwimming)
        {
            errorMessage = $"Can't clear resource while swimming";
            return false;
        }

        // Check Claim Permissions
        var canInteract = ClaimState.CanInteractWithTile(Target.ParentSmallTile, ClaimPermission.Build);
        if (!canInteract)
        {
            errorMessage = $"You require build permission to clear this resource.";
            return false;
        }

        errorMessage = "";
        return true;
    }

    protected override void Execute()
    {
        PlayerActionController.Shared.CancelMoveInstant();
        LocalPlayerAction.ExtractOn(Target.ParentSmallTile, Recipe, ResourceEntityId, true);
    }

    public override ContextualEntry ToContextual()
    {
        return CreateContextual(interruptMove: true, showErrorBanner: true, priority: -500);
    }

    protected override void PlayerPathfinding(System.Action atDestination)
    {
        LocalPlayerAction.FollowPathToResource(ResourceEntityId, Target.ParentSmallTile, (int)ActivationRange, atDestination);
    }

    protected override void DeployablePathfinding(System.Action atDestination, float deployableRadius, MovementType deployableMovementType)
    {
        LocalPlayerAction.FollowDeployablePathToResource(ResourceState, deployableMovementType, (int)(ActivationRange + deployableRadius), atDestination);
    }
}