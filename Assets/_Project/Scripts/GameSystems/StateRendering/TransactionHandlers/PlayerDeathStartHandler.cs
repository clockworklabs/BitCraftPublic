using System.Collections.Generic;
using System.Collections;
using BitCraft.Spacetime;
using BitCraft;

public class PlayerDeathStartHandler : TransactionHandler<PlayerDeathTimer>
{
    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnPlayerDeathStart += Handle;
    }

    public override void React(ReducerEventContext ev, ulong actorId, PlayerDeathTimer timer)
    {
        var playerEntityId = timer.PlayerEntityId;
        var vem = MainSceneController.Shared.VisibleEntityManager;
        if (vem.Players.ContainsKey(playerEntityId))
        {
            Player player = vem.Players[playerEntityId];

            player.StopMove(false, false, false);
            player.Deployable?.Disembark(player);
            player.Animator.PlayActionAnimation(AnimatedPlayerAction.Death, PlayerActionLayer.Base);
        }
    }
}