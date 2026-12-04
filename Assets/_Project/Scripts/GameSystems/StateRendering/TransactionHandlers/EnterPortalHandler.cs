using BitCraft.Spacetime;
using BitCraft;

public class EnterPortalHandler : TransactionHandler<PlayerPortalEnterRequest>
{
    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnPortalEnter += Handle;
    }

    public override void React(ReducerEventContext ev, ulong actorId, PlayerPortalEnterRequest request)
    {
        //Reducer events keep arriving while the main scene is not up
        // and there is nothing to render the portal transition into.
        if (MainSceneController.Shared == null)
        {
            return;
        }

        var isLocalPlayer = Player.IsLocal(actorId);
        var vem = MainSceneController.Shared.VisibleEntityManager;

        bool changeDimensions = isLocalPlayer;
        if (!isLocalPlayer)
        {
            var localMobileState = MobileEntityState.Get(Player.LocalEntityId);
            //The local player's mobile entity state is not present. We likely received this
            //update while logged out or not fully initialized
            if (localMobileState == null)
            {
                return;
            }

            //Player may be a passenger in a deployable that's changing dimensions.
            //We can't check neither MountingState nor VEM since those get cleared right before this handler is called.
            //We also can't rely on Dimensions.CurrentDimensionId, so now we have this hack
            changeDimensions = localMobileState.Dimension != Dimensions.CurrentDimension?.DimensionId;
        }

        if (changeDimensions)
        {
            LocalPlayerAction.BlockMovement = true;
            // Reset minimap path. Needs to be done between the teleport follow-up.
            LocalPlayerAction.ClearPath();
            GameInitializer.Shared.LoadWorldResources(0.5f);
            //Dimensions.OnBeforeTeleport(request.Destination.Dimension); //Called by MainSceneController.UsePortal
            Dimensions.StartDimensionChange();
        }
        //EnterPortalDestination
        else if (vem.Players.ContainsKey(actorId))
        {
            Player player = vem.Players[actorId];
            player.OnTeleportEnded();
        }
    }
}