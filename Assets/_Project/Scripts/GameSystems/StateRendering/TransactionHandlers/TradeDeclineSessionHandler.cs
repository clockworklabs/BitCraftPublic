using BitCraft.Internationalization;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;

public class TradeDeclineSessionHandler : TransactionHandler<PlayerTradeDeclineSessionRequest>
{
    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnTradeDeclineSession += Handle;
    }

    public override void React(ReducerEventContext ev, ulong actorId, PlayerTradeDeclineSessionRequest request)
    {
        var sessionEntityId = request.SessionEntityId;
        if (!TradeSessionState.TryGet(sessionEntityId, out var session))
        {
            return;
        }

        if (!Player.IsLocal(session.InitiatorEntityId))
        {
            return;
        }

        var otherPlayer = PlayerState.Get(session.AcceptorEntityId);
        UIState.ShowBannerNotification($"{I18N.DontLocalize(otherPlayer.CensoredUsername)} declined to trade.", NotificationSeverity.ActionDenied);
        Player.Local.CancelAllProgressBars();
    }
}