using BitCraft.Spacetime;

internal class CollectCraftHandler : TransactionHandler<PlayerCraftCollectRequest>
{
    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnCraftCollect += Handle;
    }

    public override void React(ReducerEventContext ev, ulong actorId, PlayerCraftCollectRequest request) { }
}