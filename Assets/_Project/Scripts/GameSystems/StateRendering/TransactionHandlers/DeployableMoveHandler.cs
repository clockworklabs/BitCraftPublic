using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using SpacetimeDB;

public class DeployableMoveHandler : TransactionHandler<PlayerDeployableMoveRequest>
{
    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnDeployableMove += Handle;
        SpacetimeService.conn.Db.DeployableMoveEvent.OnInsert += DeployableMoveEvent_OnInsert;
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

            if (ev.Event.Status is Status.Failed(var message))
            {
                var silent = (message is "You are incapacitated." or "\"You can't go here!\"") || message.StartsWith('~');
                OnTransactionError(deployable.DriverEntityId, ev, silent: silent);
            }
        }
    }

    public override void React(ReducerEventContext ev, ulong actorId, PlayerDeployableMoveRequest request)
    {
        ReactToMove(request);
    }

    private static void DeployableMoveEvent_OnInsert(EventContext _, DeployableMoveEvent moveEvent)
    {
        if (Player.IsLocal(moveEvent.ActorId))
        {
            return;
        }

        ReactToMove(moveEvent.Request, moveEvent.IsFollow);
    }

    private static void ReactToMove(PlayerDeployableMoveRequest request, bool isFollow = false)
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
                        Reducer reducer = isFollow ? new Reducer.DeployableFollow(request) : new Reducer.DeployableMove(request);
                        deployable.InterpolateMove(reducer, request.Origin.Coordinates, request.Destination.Coordinates);
                    }
                }
            }
        }
    }
}