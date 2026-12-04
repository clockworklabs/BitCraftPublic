using BitCraft.Spacetime;
using BitCraft;
using BitCraft.UI.Randy;
using System.Diagnostics;
using System;

public class CheatWarpHandler : TransactionHandler<CheatWarpRequest>
{
    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnCheatWarp += Handle;
    }

    private void OnDimensionChanged(DimensionDescriptionState sourceDimension, DimensionDescriptionState targetDimension)
    {
        CameraController.Instance.CutToWorld();
        Dimensions.OnAfterDimensionChanged -= OnDimensionChanged;
    }

    public override void React(ReducerEventContext ev, ulong actorId, CheatWarpRequest request)
    {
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

            Dimensions.OnBeforeTeleport(request.Location.Dimension);
            Dimensions.StartDimensionChange();
#if UNITY_EDITOR
            PlayerActionController.Shared.DbgReplayAction();
#endif
            Dimensions.OnAfterDimensionChanged += OnDimensionChanged;
        }
        else if (vem.Players.ContainsKey(actorId))
        {
            // Handle a short teleport from another player
            Player player = vem.Players[actorId];
            player.OnTeleportEnded();
        }
    }

}