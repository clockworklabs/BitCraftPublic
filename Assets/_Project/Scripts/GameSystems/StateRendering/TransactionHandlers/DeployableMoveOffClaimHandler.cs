using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;

public class DeployableMoveOffClaimHandler : TransactionHandler<ulong>
{
    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnDeployableMoveOffClaim += Handle;
    }


    public override void React(ReducerEventContext ev, ulong actorId, ulong deployableEntityId)
    {
        var vem = MainSceneController.Shared.VisibleEntityManager;

        if (vem.Deployables.TryGetValue(deployableEntityId, out var deployable))
        {
            deployable.DisembarkAll();
            deployable.RefreshPosition();
        }
    }
}