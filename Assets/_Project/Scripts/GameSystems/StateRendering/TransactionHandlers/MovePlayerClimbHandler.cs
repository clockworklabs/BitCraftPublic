using BitCraft;
using BitCraft.Spacetime;

public class MovePlayerClimbHandler : TransactionHandler<PlayerClimbRequest>
{
    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnPlayerClimbStart += Handle;
        SpacetimeService.conn.Reducers.OnPlayerClimb += Handle;
    }

    public override void Cancel(ReducerEventContext ev, ulong actorId, PlayerClimbRequest request)
    {
        if (ev.Event.Status is SpacetimeDB.Status.Failed(var message))
        {
            var silent = message == "You are incapacitated.";
            if (!silent && MainSceneController.Shared.VisibleEntityManager.Players.TryGetValue(actorId, out var player))
            {
                player.CancelMove(ev);
                player.CancelAllAnimations();
            }

            OnTransactionError(actorId, ev, silent: silent);
        }
        QuickClimbController.EnableCliffUpdate(true);
    }

    public override void React(ReducerEventContext ev, ulong actorId, PlayerClimbRequest args)
    {
        // Enable Hold-To-Move at the end of a climb. If player doesn't have the button held it'll clear itself.
        if (actorId == Player.LocalEntityId && ev.Event.Reducer is Reducer.PlayerClimb)
        {
            PlayerActionController.Shared.ReenableHoldToMove();
            QuickClimbController.EnableCliffUpdate(true);
        }
    }
}