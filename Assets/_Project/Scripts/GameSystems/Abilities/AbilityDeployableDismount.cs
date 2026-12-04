using BitCraft.Spacetime;
using BitCraft.UI.Randy;

public class AbilityDeployableDismount : AbilityBase
{
    public override string Title => DeployableDesc.Get(DeployableStateV2.DeployableDescriptionId).MovementType == MovementType.Water ? "Disembark" : "Dismount";
    private ulong DeployableEntityId { get; set; }
    private DeployableStateV2 DeployableStateV2 => DeployableStateV2.Get(DeployableEntityId);

    public AbilityDeployableDismount(ulong deployableEntityId)
    {
        DeployableEntityId = deployableEntityId;
    }

    public override bool IsEnabled()
    {
        if (DeployableEntityId == 0 || Player.Local.Deployable?.EntityId != DeployableEntityId)
        {
            // Not the player's current deployable
            return false;
        }

        var vem = MainSceneController.Shared.VisibleEntityManager;
        if (!vem.Deployables.TryGetValue(DeployableEntityId, out var _))
        {
            // Deployable is not visible?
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
        PlayerActionController.Shared.CancelMoveInstant();
        LocalPlayerAction.DismountDeployable(Player.Local.LocalFloatCoordinates, Player.Local.IsPassenger);
        PlayerActionController.Shared.SelectCell(null);
    }

    public override ContextualEntry ToContextual()
    {
        return CreateContextual(interruptMove: true, showErrorBanner: true, priority: 1000);
    }
}