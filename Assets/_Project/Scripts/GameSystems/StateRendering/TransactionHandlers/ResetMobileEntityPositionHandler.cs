using System.Collections.Generic;
using System.Linq;
using BitCraft.UI;
using BitCraft.Spacetime;
using UnityEngine;

public class ResetMobileEntityPositionHandler : TransactionHandler<ResetMobileEntityTimer>
{
    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnResetMobileEntityPosition += Handle;
    }

    public override void React(ReducerEventContext ev, ulong actorId, ResetMobileEntityTimer timer)
    {
        var playerId = timer.OwnerEntityId;
        var vem = MainSceneController.Shared.VisibleEntityManager;
        if (vem.Players.TryGetValue(playerId, out var player))
        {
            player.CancelMove(ev);
        }
    }
}