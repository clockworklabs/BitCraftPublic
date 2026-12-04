using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using SpacetimeDB;

public class DeployableFollowHandler : TransactionHandler<PlayerDeployableMoveRequest>
{
    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnDeployableFollow += Handle;
    }


    public override void Cancel(ReducerEventContext ev, ulong actorId, PlayerDeployableMoveRequest request)
    {
        var deployableId = request.DeployableEntityId;
        if (!DeployableStateV2.TryGet(deployableId, out var _))
        {
            return;
        }

        var vem = MainSceneController.Shared.VisibleEntityManager;
        if (vem.Deployables.ContainsKey(deployableId))
        {
            var deployable = vem.Deployables[deployableId];
            deployable.CancelMove(ev);
        }
    }

    public override void React(ReducerEventContext ev, ulong actorId, PlayerDeployableMoveRequest request)
    {
        var vem = MainSceneController.Shared.VisibleEntityManager;
        var deployableId = request.DeployableEntityId;
        if (!DeployableStateV2.TryGet(deployableId, out var _))
        {
            return;
        }

        if (MobileEntityState.TryGet(deployableId, out var deployableLocation))
        {
            var deployableCoord = deployableLocation.Location;
            if (MainSceneController.Shared.EntityIsVisible(deployableCoord.ParentLargeTile))
            {
                if (vem.Deployables.TryGetValue(deployableId, out var deployable))
                {
                    // Update Deployable
                    if (deployable != DeployableEntity.Local)
                    {
                        deployable.InterpolateMove(ev, request.Origin.Coordinates, request.Destination.Coordinates);
                    }
                }
            }
        }
    }
}