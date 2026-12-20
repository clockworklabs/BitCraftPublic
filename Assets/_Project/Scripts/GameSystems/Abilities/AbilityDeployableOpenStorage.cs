using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using System;
using System.Linq;

public class AbilityDeployableOpenStorage : AbilityBase
{
    public override string Title
    {
        get
        {
            return IsBarter ? $"View {{0}}|~{DeployableStateV2.Description.Name}" : $"View {{0}} Storage|~{DeployableStateV2.Description.Name}";
        }
    }

    private ulong DeployableEntityId { get; set; }
    private DeployableStateV2 DeployableStateV2 => DeployableStateV2.Get(DeployableEntityId);

    protected override FloatHexTile Target => MobileEntityState.Get(DeployableEntityId).Location;

    protected override float ActivationRange => ParametersDesc.Values.WithdrawFromDeployablesRange;

    private bool IsBarter => DeployableStateV2.Description.Barter > 0;

    public AbilityDeployableOpenStorage(ulong deployableEntityId)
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

        var inventories = SpacetimeService.conn.Db.InventoryState.OwnerEntityId.Filter(DeployableEntityId);
        if (!inventories.Any(inv => inv.Size > 0))
        {
            // No inventories to open
            return false;
        }

        if (DeployableStateV2.OwnerId != Player.LocalEntityId && DeployableStateV2.Description.DeployableType != DeployableType.Stall)
        {
            // Only owner can look at storage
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
        UIState.OpenInterior(DeployableEntityId);
        PlayerActionController.Shared.SelectCell(null);
    }

    public override ContextualEntry ToContextual()
    {
        return CreateContextual(interruptMove: true, showErrorBanner: true, priority: 900);
    }
}