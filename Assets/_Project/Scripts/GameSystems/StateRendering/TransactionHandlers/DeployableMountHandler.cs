using System.Collections.Generic;
using BitCraft.Spacetime;

public class DeployableMountHandler : TransactionHandler<PlayerDeployableMountRequest>
{
    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnDeployableMount += Handle;
    }

    public override void React(ReducerEventContext ev, ulong actorId, PlayerDeployableMountRequest request)
    {
        var vem = MainSceneController.Shared.VisibleEntityManager;

        if (vem.Players.TryGetValue(actorId, out var player) &&
            vem.Deployables.TryGetValue(request.DeployableEntityId, out var deployable))
        {
            if (MountingState.TryGet(player.EntityId, out var mountingState))
            {
                var slot = mountingState.DeployableSlot;
                deployable.Board(player, slot);
                player.RefreshPosition();
                if (player == Player.Local)
                {
                    LocalPlayerAction.BlockMovement = false;
                    LocalPlayerAction.ClearPath();
                }
            }
        }

    }
}