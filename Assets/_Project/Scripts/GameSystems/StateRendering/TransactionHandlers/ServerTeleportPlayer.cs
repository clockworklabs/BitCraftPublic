using BitCraft.Spacetime;
using BitCraft;
using BitCraft.UI.Randy;
using UnityEngine;

public class ServerTeleportPlayerHandler : TransactionHandler<TeleportPlayerTimer>
{
    public override void Subscribe()
    {
        SpacetimeService.conn.Db.ServerTeleportEvent.OnInsert += OnServerTeleport;
    }

    private static void OnServerTeleport(EventContext _, ServerTeleportEvent teleportEvent)
    {
        if (MainSceneController.Shared == null || Player.Local == null)
        {
            return;
        }

        var actorId = teleportEvent.PlayerEntityId;
        var isLocalPlayer = Player.IsLocal(actorId);
        var vem = MainSceneController.Shared.VisibleEntityManager;
        if (isLocalPlayer)
        {
            Player.Local.Deployable?.Disembark(Player.Local);
        }
        else if (vem.Players.TryGetValue(actorId, out var player))
        {
            player.Deployable?.Disembark(player);
        }

        if (isLocalPlayer)
        {
            var location = MobileEntityState.Get(actorId);
            if (location == null)
            {
                return;
            }

            LocalPlayerAction.BlockMovement = true;
            // Reset minimap path. Needs to be done between the teleport follow-up.
            LocalPlayerAction.ClearPath();
            Player.Local.StopMove(false, true, false);
            PlayerActionController.Shared.CancelMoveInstant();


            GameInitializer.Shared.LoadWorldResources(0.5f);

            Dimensions.OnBeforeTeleport(location.Dimension);
            Dimensions.StartDimensionChange();

            switch (teleportEvent.Reason)
            {
                case ServerTeleportReason.RuinCollapse:
                    UIState.ShowBannerNotification("Ancient ruin collapsed. You were teleported outside", NotificationSeverity.Info);
                    break;

                case ServerTeleportReason.InteriorDeconstructed:
                    UIState.ShowBannerNotification("The building you were in was deconstructed. You were teleported outside", NotificationSeverity.Info);
                    break;

                case ServerTeleportReason.PlayerHousingChangedLocation:
                    UIState.ShowBannerNotification("The building you were in changed location. You were teleported outside", NotificationSeverity.Info);
                    break;

                case ServerTeleportReason.PlayerHousingDeconstructed:
                    UIState.ShowBannerNotification("The building you were in was destroyed. You were teleported outside", NotificationSeverity.Info);
                    break;

                case ServerTeleportReason.PlayerHousingUnderMaintenance:
                    UIState.ShowBannerNotification("The building you were in is being modified. You were teleported outside", NotificationSeverity.Info);
                    break;

                case ServerTeleportReason.PlayerDied:
                    // The player is probably aware that he died and will respawn home.
                    break;

                case ServerTeleportReason.TeleportItem:
                    // That teleport was planned. No need to pop a message.
                    break;

                default:
                    Debug.LogError("Unhandled case: " + teleportEvent.Reason);
                    break;
            }
        }
        // PlayerTeleportEvent handles remote teleport completion.
    }
}