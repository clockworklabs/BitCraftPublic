using BitCraft.Spacetime;
using BitCraft.VFX;

internal class PassiveCraftCollectHandler : TransactionHandler<ulong>
{
    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnPassiveCraftCollect += Handle;
    }

    public override void React(ReducerEventContext ev, ulong actorId, ulong craftEntityId)
    {
        // Should be a table.OnDelete event
//        VfxEvents.RaisePassiveCraftEvent(request.BuildingEntityId, VfxEvents.PassiveCraftEventType.ItemCollected, -1, request.Index);
    }
}

internal class PassiveCraftCollectAllHandler : TransactionHandler<ulong>
{
    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnPassiveCraftCollectAll += Handle;
    }

    public override void React(ReducerEventContext ev, ulong actorId, ulong buildingEntityId)
    {
        VfxEvents.RaisePassiveCraftEvent(buildingEntityId, VfxEvents.PassiveCraftEventType.AllItemsCollected, -1, -1);
    }
}