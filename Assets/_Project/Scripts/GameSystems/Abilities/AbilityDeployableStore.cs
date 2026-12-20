using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using System;

public class AbilityDeployableStore : AbilityBase
{
    public override string Title => $"Collect {{0}} to Vault|~{DeployableStateV2.Description.Name}";

    private ulong DeployableEntityId { get; set; }
    private DeployableStateV2 DeployableStateV2 => DeployableStateV2.Get(DeployableEntityId);
    private bool IsMountedOnTarget => MountingState.Get(Player.LocalEntityId)?.DeployableEntityId == DeployableEntityId;

    protected override FloatHexTile Target => MobileEntityState.Get(DeployableEntityId).Location;

    protected override float ActivationRange => IsMountedOnTarget ? float.MaxValue : 1;

    public AbilityDeployableStore(ulong deployableEntityId)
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
        if (SpacetimeService.global.Db.EmpireSiegeEngineState.EntityId.Find(DeployableEntityId) != null)
        {
            // Siege engines can't be stored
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
        UIState.CloseInterior(DeployableEntityId);
        if (Player.Local.Deployable != null)
        {
            Player.Local.Deployable.InterruptMoveAnimation();
        }
        PlayerActionController.Shared.CancelMoveInstant();
        RequestManager.Shared.StoreDeployable(DeployableEntityId, false);
        PlayerActionController.Shared.SelectCell(null);
    }

    public override ContextualEntry ToContextual()
    {
        return CreateContextual(interruptMove: true, showErrorBanner: true, priority: -600);
    }
}