using System.Collections.Generic;
using System.Collections;
using BitCraft.Spacetime;
using BitCraft;

public class PlayerRespawnHandler : TransactionHandler<bool>
{
    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnPlayerRespawn += Handle;
    }

    public override void React(ReducerEventContext ev, ulong actorId, bool teleportHome)
    {
        var isLocalPlayer = Player.IsLocal(actorId);
        var vem = MainSceneController.Shared.VisibleEntityManager;

        if (teleportHome)
        {
            if (isLocalPlayer)
            {
                LocalPlayerAction.BlockMovement = true;
                // Reset minimap path. Needs to be done between the teleport follow-up.
                LocalPlayerAction.ClearPath();

                GameInitializer.Shared.LoadWorldResources(0.5f);

                Dimensions.OnBeforeTeleport(Player.Local.State.TeleportLocation.Location.Dimension);
                Dimensions.StartDimensionChange();
            }
            else if (vem.Players.ContainsKey(actorId))
            {
                // Handle a short teleport from another player
                Player player = vem.Players[actorId];
                player.OnTeleportEnded();
            }
        }
    }
}