using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using System;
using System.Linq;

public class AbilityProjectSiteOpenUI : AbilityBase
{
    public override string Title => "Build";

    private ulong ProjectSiteEntityId => ProjectSiteState.EntityId;

    protected FloatHexTile _target;
    protected override FloatHexTile Target => _target;

    private ProjectSiteState ProjectSiteState => _entityId != 0 ? ProjectSiteState.Get(_entityId) : ProjectSiteState.GetProjectSiteAt(Target.ParentSmallTile);
    private readonly ulong _entityId;

    protected override float ActivationRange => 1f;

    public AbilityProjectSiteOpenUI(FloatHexTile target, ulong entityId = 0)
    {
        _target = target;
        _entityId = entityId;
    }

    public override bool IsEnabled()
    {
        if (ProjectSiteState == null)
        {
            return false;
        }

        var claim = ClaimState.GetClaimDescOnTile(Target.ParentSmallTile);
        if (claim != null)
        {
            if (claim.Neutral)
            {
                return false;
            }

            if (claim.Members.FirstOrDefault(x => x.PlayerEntityId == Player.LocalEntityId) == null)
            {
                return false;
            }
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

        if (ProjectSiteState.OwnerId != 0 && !ClaimState.CanInteractWithTile(Target.ParentSmallTile, ClaimPermission.Usage))
        {
            errorMessage = "Can't use someone else's construction site";
            return false;
        }

        errorMessage = "";
        return true;
    }

    protected override void Execute()
    {
        PlayerActionController.Shared.CancelMoveInstant();
        UIState.OpenInterior(ProjectSiteEntityId);
    }

    protected override bool Pathfind(Action atDestination)
    {
        return PathfindToFootprints(ProjectSiteState.Footprint, atDestination);
    }

    public override ContextualEntry ToContextual()
    {
        return CreateContextual(interruptMove: true, showErrorBanner: true, priority: 1000);
    }
}