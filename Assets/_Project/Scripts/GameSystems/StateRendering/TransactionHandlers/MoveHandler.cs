using BitCraft;
using BitCraft.Spacetime;
using SpacetimeDB;

public class MoveHandler : TransactionHandler<PlayerMoveRequest>
{
    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnPlayerMove += Handle;
        SpacetimeService.conn.Db.PlayerMoveEvent.OnInsert += PlayerMoveEvent_OnInsert;
    }

    public override void Cancel(ReducerEventContext ev, ulong actorId, PlayerMoveRequest request)
    {
        //Don't show error notifications on cancel
        var vem = MainSceneController.Shared.VisibleEntityManager;
        if (vem.Players.TryGetValue(actorId, out var player) && HealthState.Get(actorId) is not { Health: <= 0f })
        {
            //All players need to process this - they may not have received THIS transaction, but there may be a move in progress
            var oc = request.Origin;
            player.CancelMove(ev);
            player.CancelAllAnimations();

            if (ev.Event.Status is Status.Failed(var message))
            {
                var silent = message == "You are incapacitated." || message.StartsWith("\"~");
                OnTransactionError(actorId, ev, silent: silent);
            }
        }
    }

    public override void React(ReducerEventContext ev, ulong actorId, PlayerMoveRequest request)
    {
        ReactToMove(actorId, request);
    }

    private static void PlayerMoveEvent_OnInsert(EventContext _, PlayerMoveEvent moveEvent)
    {
        // The calling connection still receives its reducer result, including
        // failures. Event-table rows restore only the remote-observer path.
        if (moveEvent.ActorId != Player.LocalEntityId)
        {
            ReactToMove(moveEvent.ActorId, moveEvent.Request);
        }
    }

    private static void ReactToMove(ulong actorId, PlayerMoveRequest request)
    {
        var vem = MainSceneController.Shared.VisibleEntityManager;
        if (vem.Players.TryGetValue(actorId, out var player))
        {
            if (player != Player.Local || CameraManager.MovingPlayer)
            {
                player.IsRpWalking = request.IsRpWalk;
                player.InterpolateMove(new Reducer.PlayerMove(request), request.Origin.Coordinates, request.Destination.Coordinates);
            }
        }
    }
}