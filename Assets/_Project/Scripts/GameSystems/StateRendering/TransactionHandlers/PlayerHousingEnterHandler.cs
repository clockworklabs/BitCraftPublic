using BitCraft.Spacetime;
using BitCraft;

public class PlayerHousingEnterHandler : TransactionHandler<PlayerHousingEnterRequest>
{

    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnPlayerHousingEnter += Handle;
    }

    public override void React(ReducerEventContext ev, ulong actorId, PlayerHousingEnterRequest request)
    {
        var isLocalPlayer = Player.IsLocal(actorId);
        var vem = MainSceneController.Shared.VisibleEntityManager;

        //PlayerHousingEnterStart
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
            //Dimensions.OnBeforeTeleport(request.Destination.Dimension); //Called by MainSceneController.InteractWithPlayerHousing or other
            Dimensions.StartDimensionChange();
        }
        //PlayerHousingEnterDestination
        else if (vem.Players.ContainsKey(actorId))
        {
            Player player = vem.Players[actorId];
            player.OnTeleportEnded();
        }
    }
}