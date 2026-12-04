using BitCraft.Spacetime;
using BitCraft.UI.Randy;

public class TradeAcceptSessionHandler : TransactionHandler<PlayerTradeAcceptSessionRequest>
{
    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnTradeAcceptSession += Handle;
        SpacetimeService.conn.Db.TradeSessionState.OnUpdate += TradeSessionState_OnUpdate;
    }

    private static void TradeSessionState_OnUpdate(EventContext _, TradeSessionState oldSession, TradeSessionState newSession)
    {
        if (oldSession.Status != TradeSessionStatus.SessionOffered ||
            newSession.Status != TradeSessionStatus.SessionAccepted ||
            !Player.IsLocal(newSession.InitiatorEntityId))
        {
            return;
        }

        Player.Local.CancelAllProgressBars();
        UIState.OpenInterior(newSession.EntityId);
    }

    public override void React(ReducerEventContext ev, ulong actorId, PlayerTradeAcceptSessionRequest request)
    {
        var sessionEntityId = request.SessionEntityId;
        if (!TradeSessionState.TryGet(sessionEntityId, out var session))
        {
            return;
        }
        var isInitiator = Player.IsLocal(session.InitiatorEntityId);
        if (!isInitiator && !Player.IsLocal(session.AcceptorEntityId))
        {
            return;
        }

        if (isInitiator)
        {
            Player.Local.CancelAllProgressBars();
        }

        UIState.OpenInterior(sessionEntityId);
    }
}