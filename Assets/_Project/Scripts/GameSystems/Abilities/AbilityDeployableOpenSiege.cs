using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;

public class AbilityDeployableOpenSiege : AbilityBase
{
    public override string Title => "Open Siege";

    private ulong DeployableEntityId { get; set; }

    protected override FloatHexTile Target => MobileEntityState.Get(DeployableEntityId).Location;

    protected override float ActivationRange => 1;

    public AbilityDeployableOpenSiege(ulong deployableEntityId)
    {
        DeployableEntityId = deployableEntityId;
    }

    public override bool IsEnabled()
    {
        var siegeEngine = SpacetimeService.global.Db.EmpireSiegeEngineState.EntityId.Find(DeployableEntityId);
        if (siegeEngine == null)
        {
            // Not a siege engine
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

        // TODO - Open client-side validation that's found on server

        errorMessage = "";
        return true;
    }

    protected override void Execute()
    {
        PlayerActionController.Shared.CancelMoveInstant();
        var vem = MainSceneController.Shared.VisibleEntityManager;
        var deployable = vem.Deployables[DeployableEntityId];
        UIState.OpenInterior(deployable.EntityId);
        PlayerActionController.Shared.SelectCell(null);
    }

    public override ContextualEntry ToContextual()
    {
        return CreateContextual(interruptMove: true, showErrorBanner: true, priority: 1000);
    }
}