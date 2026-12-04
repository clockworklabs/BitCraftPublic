using System.Collections.Generic;
using System.Collections;
using BitCraft.Spacetime;
using BitCraft;

public class PlayerDeathHandler : TransactionHandler<PlayerDeathTimer>
{
    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnPlayerDeathStart += Handle;
    }

    public override void React(ReducerEventContext ev, ulong actorId, PlayerDeathTimer timer)
    {
        var isLocalPlayer = Player.IsLocal(timer.PlayerEntityId);
        if (isLocalPlayer)
        {
            // Reset minimap path. Needs to be done between the teleport follow-up.
            LocalPlayerAction.ClearPath();
        }
    }
}