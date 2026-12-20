using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using System;
using System.Linq;

public class AbilityDeployableToggle : AbilityBase
{
    public override string Title => $"Toggle {{0}}|~{DeployableDesc.Get(CollectibleId).Name}";

    private int CollectibleId { get; set; }

    const float RecallDistance = 100f;

    private DeployableCollectibleState DeployableCollectibleState
    {
        get
        {
            return SpacetimeService.conn.Db.DeployableCollectibleState.OwnerEntityId.Filter(Player.LocalEntityId).FirstOrDefault(ds => DeployableDesc.Get(ds.DeployableDescId).DeployFromCollectibleId == CollectibleId);
        }
    }

    protected override FloatHexTile Target => DeployableCollectibleState.Location == null ? Player.Local.LocalFloatCoordinates : (FloatHexTile)DeployableCollectibleState.Location.Coordinates;

    private bool IsMountedOnTarget => MountingState.Get(Player.LocalEntityId)?.DeployableEntityId == DeployableCollectibleState.DeployableEntityId;

    private bool RequiresRecovery => !IsMountedOnTarget && DeployableCollectibleState.Location != null &&
        (Target.Dimension != Player.Local.LocalFloatCoordinates.Dimension ||
         Target.DistanceTo(Player.Local.LocalFloatCoordinates) > RecallDistance);

    protected override float ActivationRange => IsMountedOnTarget || RequiresRecovery ? float.MaxValue : 1;

    public AbilityDeployableToggle(int collectibleId)
    {
        CollectibleId = collectibleId;
    }

    public override bool IsEnabled()
    {
        if (DeployableCollectibleState.Location != null)
        {
            if (RequiresRecovery)
            {
                return SpacetimeService.global.Db.EmpireSiegeEngineState.EntityId.Find(DeployableCollectibleState.DeployableEntityId) == null;
            }

            var storeAbility = new AbilityDeployableStore(DeployableCollectibleState.DeployableEntityId);
            return storeAbility.IsEnabled();
        }

        var deployAbility = new AbilityDeployableDeploy(CollectibleId);
        return deployAbility.IsEnabled();
    }

    public override bool Evaluate(out string errorMessage)
    {
        if (DeployableCollectibleState.Location != null)
        {
            if (RequiresRecovery)
            {
                var enabled = IsEnabled();
                errorMessage = enabled ? "" : "You can't do that";
                return enabled;
            }

            var storeAbility = new AbilityDeployableStore(DeployableCollectibleState.DeployableEntityId);
            return storeAbility.Evaluate(out errorMessage);
        }

        var deployAbility = new AbilityDeployableDeploy(CollectibleId);
        return deployAbility.Evaluate(out errorMessage);
    }

    protected override void Execute()
    {
        if (DeployableCollectibleState.Location != null)
        {
            if (RequiresRecovery)
            {
                UIState.CloseInterior((ulong)DeployableCollectibleState.DeployableEntityId);
                if (Player.Local.Deployable != null)
                {
                    Player.Local.Deployable.InterruptMoveAnimation();
                }
                PlayerActionController.Shared.CancelMoveInstant();
                RequestManager.Shared.StoreDeployable((ulong)DeployableCollectibleState.DeployableEntityId, true);
                PlayerActionController.Shared.SelectCell(null);
                return;
            }

            var storeAbility = new AbilityDeployableStore(DeployableCollectibleState.DeployableEntityId);
            storeAbility.TryExecute(out var _);
            return;
        }

        var deployAbility = new AbilityDeployableDeploy(CollectibleId);
        deployAbility.TryExecute(out var _);
    }
}