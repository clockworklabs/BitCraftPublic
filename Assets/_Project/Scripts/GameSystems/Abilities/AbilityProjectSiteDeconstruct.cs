using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using RishUI.MemoryManagement;
using System.Linq;

public class AbilityProjectSiteDeconstruct : AbilityBase
{
    public override string Title => "Deconstruct";

    private ulong ProjectSiteEntityId => ProjectSiteState.EntityId;

    protected FloatHexTile _target;

    protected override FloatHexTile Target => _target;

    private ProjectSiteState ProjectSiteState => _entityId != 0 ? ProjectSiteState.Get(_entityId) : ProjectSiteState.GetProjectSiteAt(Target.ParentSmallTile);
    private readonly ulong _entityId;

    protected override float ActivationRange => 1f;

    public AbilityProjectSiteDeconstruct(FloatHexTile target, ulong entityId = 0)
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

        if (!ClaimState.CanInteractWithTile(Target.ParentSmallTile, ClaimPermission.Build))
        {
            errorMessage = "You do not have permission to destroy this construction site";
            return false;
        }

        errorMessage = "";
        return true;
    }

    protected override void Execute()
    {
        using (ManagedContext.New())
        {
            UIState.ShowTakeover(new SimpleTakeover
            {
                title = "Abandon Project Site",
                message = "All <style=highlight>progress</style> and <style=highlight>materials</style> will be lost!",
                submitText = "Ok",
                showCancel = true,
                submitAction = () => RequestManager.Shared.CancelProjectSite(ProjectSiteEntityId)
            });
        }
    }

    protected override bool Pathfind(System.Action atDestination)
    {
        return PathfindToFootprints(ProjectSiteState.Footprint, atDestination);
    }

    public override ContextualEntry ToContextual()
    {
        return CreateContextual(interruptMove: true, showErrorBanner: true, priority: -310);
    }
}