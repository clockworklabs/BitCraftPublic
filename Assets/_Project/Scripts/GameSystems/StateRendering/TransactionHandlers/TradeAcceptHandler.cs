using BitCraft.Spacetime;
using BitCraft.UI.Randy;

public class TradeAcceptHandler : TransactionHandler<PlayerTradeAcceptRequest>
{
    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnTradeAccept += Handle;
        SpacetimeService.conn.Db.TradeSessionState.OnUpdate += TradeSessionState_OnUpdate;
    }

    private static void TradeSessionState_OnUpdate(EventContext _, TradeSessionState oldSession, TradeSessionState newSession)
    {
        if (oldSession.Status == TradeSessionStatus.SessionResolved ||
            newSession.Status != TradeSessionStatus.SessionResolved ||
            !string.IsNullOrEmpty(newSession.ResolutionMessage) ||
            (!Player.IsLocal(newSession.InitiatorEntityId) && !Player.IsLocal(newSession.AcceptorEntityId)))
        {
            return;
        }

        UIState.CloseInterior(newSession.EntityId);
    }

    public override void React(ReducerEventContext ev, ulong actorId, PlayerTradeAcceptRequest request)
    {
        var sessionEntityId = request.SessionEntityId;
        if (!TradeSessionState.TryGet(sessionEntityId, out var session))
        {
            return;
        }

        if (session.Status != TradeSessionStatus.SessionResolved)
        {
            return;
        }

        if (!Player.IsLocal(session.InitiatorEntityId) && !Player.IsLocal(session.AcceptorEntityId))
        {
            return;
        }

        UIState.CloseInterior(sessionEntityId);
    }
}