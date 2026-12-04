using System.Collections.Generic;
using BitCraft.Spacetime;
using BitCraft.VFX;

internal class PassiveCraftCancelHandler : TransactionHandler<ulong>
{
    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnPassiveCraftCancel += React;
    }

    private void React(ReducerEventContext ev, ulong entityId)
    {
        // TODO? This should probably be triggered on a PassiveCraftState.OnDelete event.
    }
}