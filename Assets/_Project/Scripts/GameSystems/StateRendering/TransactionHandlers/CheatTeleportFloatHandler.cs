using System.Collections.Generic;
using BitCraft.Spacetime;
using BitCraft;

public class CheatTeleportFloatHandler : TransactionHandler<CheatTeleportFloatRequest>
{
    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnCheatTeleportFloat += Handle;
    }

    public override void React(ReducerEventContext ev, ulong actorId, CheatTeleportFloatRequest request)
    {
#if UNITY_EDITOR
        var isLocalPlayer = Player.IsLocal(actorId);
        var vem = MainSceneController.Shared.VisibleEntityManager;
        if (isLocalPlayer || vem.Players.ContainsKey(actorId))
        {
            Player player = vem.Players[actorId];
            player.Deployable?.Disembark(player);
        }

        if (isLocalPlayer)
        {
            LocalPlayerAction.BlockMovement = true;
            // Reset minimap path. Needs to be done between the teleport follow-up.
            LocalPlayerAction.ClearPath();

            GameInitializer.Shared.LoadWorldResources(0.5f);

            Dimensions.OnBeforeTeleport(request.Destination.Dimension);
            Dimensions.StartDimensionChange();
            PlayerActionController.Shared.DbgReplayAction();
        }
        else if (vem.Players.ContainsKey(actorId))
        {
            // Handle a short teleport from another player
            Player player = vem.Players[actorId];
            player.OnTeleportEnded();
        }
#endif
    }
}