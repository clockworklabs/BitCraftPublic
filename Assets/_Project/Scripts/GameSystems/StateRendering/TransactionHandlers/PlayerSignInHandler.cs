using System;
using System.Collections.Generic;
using BitCraft;
using BitCraft.Spacetime;

public class PlayerSignInHandler : TransactionHandler<PlayerSignInRequest>
{
    public static event Action SignedIn;

    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnSignIn += Handle;
    }

    public override void React(ReducerEventContext ev, ulong actorId, PlayerSignInRequest request)
    {
        if (Player.Local == null)
        {
            UnityEngine.Debug.LogError("null Player.Local on PlayerSignInHandler.React, this will crash.");
            return;
        }

        if (Player.IsLocal(request.OwnerEntityId))
        {
            if (GameInitializer.Shared.SignInReceived) return;

            // Local player sign in is handled as a special case
            Player.Local.Init();
            SignedIn?.Invoke();

            // This somehow fixes a WASD sticky camera bug
            HotkeysActions.BasicControls.Disable();
            HotkeysActions.Hotkeys.Disable();
            HotkeysActions.BasicControls.Enable();
            HotkeysActions.Hotkeys.Enable();

            AbilityState.Init();
            return;
        }
        var playerState = PlayerState.Get(request.OwnerEntityId);
        if (playerState == null)
        {
            // A player signed-in off-chunks but updated a global table like vault
            return;
        }

        var vem = MainSceneController.Shared.VisibleEntityManager;
        if (MainSceneController.Shared.EntityIsVisible(playerState.LargeHexTileCoordinates))
        {
            // Board deployable if spawning
            if (MountingState.TryGet(playerState.EntityId, out var mountingState))
            {
                if (vem.Deployables.TryGetValue(mountingState.DeployableEntityId, out var deployable))
                {
                    var slot = mountingState.DeployableSlot;
                    if (vem.Players.TryGetValue(request.OwnerEntityId, out var player))
                    {
                        deployable.Board(player, slot);
                    }
                }
            }
        }
    }
}