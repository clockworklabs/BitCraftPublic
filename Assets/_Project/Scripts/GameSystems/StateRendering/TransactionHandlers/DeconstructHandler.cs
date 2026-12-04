using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;

public class DeconstructStartHandler : TransactionHandler<PlayerBuildingDeconstructRequest>
{
    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnBuildingDeconstructStart += Handle;
    }
}