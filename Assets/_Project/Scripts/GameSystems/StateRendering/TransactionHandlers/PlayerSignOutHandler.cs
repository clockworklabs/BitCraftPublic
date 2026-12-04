using System;


//This isn't used currently
public class PlayerSignOutHandler
{
    public static event Action SignedOut;

    /*
    private static readonly List<string> HandledRequests = new List<string>
        {"sign_out"};

    public override List<string> RequestTypes()
    {
        return HandledRequests;
    }

    public override void React(EventContext ev, ulong actorId, REPLAAACEMEEEE args)
    {
        var ev = transaction.Event;
        var request = ev.Request.SignOut;
        var playerId = request.EntityId;
        var vem = MainSceneController.Shared.VisibleEntityManager;

        if (Player.IsLocal(playerId))
        {
            vem.Clear(true);
            SignedOut?.Invoke();
            GameState.ClearTables(); // might seem redundant, but we need to make sure the chunks are cleared to avoid bypassing some initialization sequence timing
        }
        else
        {
            for (int i = 0, n = UIState.InteriorsCount; i < n; i++)
            {
                if (TradeSessionState.TryGet(tradeSessionId, out var tradeSession))
                {
                    if (tradeSession.InitiatorEntityId == playerId || tradeSession.AcceptorEntityId == playerId)
                    {
                        var otherPlayer = PlayerState.Get(playerId);
                        UIState.ShowBannerNotification($"{otherPlayer.Username} signed out.");
                        UIState.CloseInterior(tradeSessionId);
                    }
                }

                if (tradeSession.InitiatorEntityId == playerId || tradeSession.AcceptorEntityId == playerId)
                {
                    var otherPlayer = GameState.PlayersTable.Get(playerId);
                    UIState.ShowBannerNotification($"{otherPlayer.Username} signed out.");
                    UIState.CloseInterior(entityId);
                }
            }
        }
    }*/
}