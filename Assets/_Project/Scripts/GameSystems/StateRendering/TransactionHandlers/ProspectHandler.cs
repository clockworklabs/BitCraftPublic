using BitCraft.Spacetime;
using BitCraft.UI.Randy;

public class ProspectHandler : TransactionHandler<int>
{
    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnProspect += Reducers_OnProspect;
    }

    private void Reducers_OnProspect(ReducerEventContext ev, int prospectingId, ulong timestamp)
    {
        Handle(ev, prospectingId);
    }

    public override void React(ReducerEventContext ev, ulong actorId, int prospectingId)
    {
        if (actorId == Player.LocalEntityId)
        {
            var prospecting = SpacetimeService.conn.Db.ProspectingState.EntityId.Find(Player.LocalEntityId);
            if (prospecting == null)
            {
                // Not an error, but no prospecting started either
                UIState.ShowBannerNotification("Did not find anything", NotificationSeverity.Info);
            }
        }
    }

}