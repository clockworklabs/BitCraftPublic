using System.Collections;
using UnityEngine;
using BitCraft.Spacetime;
using BitCraft;

public class TeleportPlayerHomeStartHandler : TransactionHandler<PlayerTeleportHomeRequest>
{
    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnPlayerTeleportHomeStart += Handle;
    }

    public static Coroutine _teleportCoroutine;

    IEnumerator DelayedLoadingScreen(float duration)
    {
        yield return new WaitForSeconds(duration);
        _teleportCoroutine = null;
    }

    public override void Cancel(ReducerEventContext ev, ulong actorId, PlayerTeleportHomeRequest request)
    {
        OnTransactionError(actorId, ev);
        if (_teleportCoroutine != null)
        {
            Player.Local.StopCoroutine(_teleportCoroutine);
            _teleportCoroutine = null;
        }
    }

    public override void React(ReducerEventContext ev, ulong actorId, PlayerTeleportHomeRequest request)
    {
        // Early exit - action has already been cancelled at this point
        if (actorId == Player.LocalEntityId && !RequestManager.Shared.IsQueued(PlayerActionType.Teleport))
        {
            return;
        }

        if (Player.IsLocal(actorId))
        {
            _teleportCoroutine = Player.Local.StartCoroutine(DelayedLoadingScreen(Player.Local.BaseActionState.DurationFloat));
        }
    }
}

public class TeleportPlayerHomeHandler : TransactionHandler<PlayerTeleportHomeRequest>
{
    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnPlayerTeleportHome += Handle;
    }

    public override void Cancel(ReducerEventContext ev, ulong actorId, PlayerTeleportHomeRequest request)
    {
        OnTransactionError(actorId, ev);
        if (TeleportPlayerHomeStartHandler._teleportCoroutine != null)
        {
            Player.Local.StopCoroutine(TeleportPlayerHomeStartHandler._teleportCoroutine);
            TeleportPlayerHomeStartHandler._teleportCoroutine = null;
        }
    }

    public override void React(ReducerEventContext ev, ulong actorId, PlayerTeleportHomeRequest request)
    {
        var isLocalPlayer = Player.IsLocal(actorId);
        var vem = MainSceneController.Shared.VisibleEntityManager;

        if (isLocalPlayer)
        {
            LocalPlayerAction.BlockMovement = true;
            // Reset minimap path. Needs to be done between the teleport follow-up.
            LocalPlayerAction.ClearPath();

            GameInitializer.Shared.LoadWorldResources(0.5f);

            //Dimensions.OnBeforeTeleport(request.Destination.Dimension); //Called in RequestManager
            Dimensions.StartDimensionChange();
            Player.Local.OnTeleportEnded(true);
        }
        else if (vem.Players.TryGetValue(actorId, out var player))
        {
            // Handle a short teleport from another player
            player.OnTeleportEnded(true);
        }
    }
}