using BitCraft.Spacetime;
using BitCraft.UI.Randy;

public class AbilityDeployableToggleAutoFollow : AbilityBase
{
    public override string Title => SpacetimeService.conn.Db.DeployableCollectibleState.DeployableEntityId.Find(DeployableEntityId).AutoFollow ? "Disable Auto-Follow" : "Enable Auto-Follow";
    private ulong DeployableEntityId { get; set; }
    private DeployableStateV2 DeployableStateV2 => DeployableStateV2.Get(DeployableEntityId);

    public AbilityDeployableToggleAutoFollow(ulong deployableEntityId)
    {
        DeployableEntityId = deployableEntityId;
    }

    public override bool IsEnabled()
    {
        if (DeployableStateV2 == null)
        {
            // Not a deployable
            return false;
        }

        if (DeployableStateV2.OwnerId != Player.LocalEntityId)
        {
            // Not the owner
            return false;
        }

        if (!DeployableStateV2.Description.CanAutoFollow)
        {
            // Cannot auto-follow
            return false;
        }

        if (SpacetimeService.conn.Db.DeployableCollectibleState.DeployableEntityId.Find(DeployableEntityId) == null)
        {
            // Probably can't happen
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

        errorMessage = "";
        return true;
    }

    protected override void Execute()
    {
        SpacetimeService.conn.Reducers.DeployableToggleAutoFollow(DeployableStateV2.Description.Id);
    }
    public override ContextualEntry ToContextual()
    {
        return CreateContextual(interruptMove: true, showErrorBanner: true, priority: -800);
    }
}