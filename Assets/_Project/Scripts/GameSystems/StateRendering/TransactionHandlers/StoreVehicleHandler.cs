using System.Collections.Generic;
using BitCraft.Spacetime;

internal class StoreDeployableHandler : TransactionHandler<DeployableStoreRequest>
{
    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnDeployableStore += Handle;
    }

    public override void React(ReducerEventContext ev, ulong actorId, DeployableStoreRequest request)
    {
        // detach all passengers
        var deployableEntityId = request.DeployableEntityId;

        var vem = MainSceneController.Shared.VisibleEntityManager;
        if (vem.Deployables.TryGetValue(deployableEntityId, out var deployable))
        {
            deployable.DisembarkAll();
        }
    }
}