using BitCraft.Spacetime;
using BitCraft.UI.Randy;

public class ItemConvertHandler : TransactionHandler<PlayerItemConvertRequest>
{
    public override void Subscribe()
    {
        SpacetimeService.conn.Reducers.OnItemConvert += Handle;
    }

    public override void React(ReducerEventContext ev, ulong actorId, PlayerItemConvertRequest request)
    {
        var vem = MainSceneController.Shared.VisibleEntityManager;
        if (!vem.Players.TryGetValue(actorId, out var player))
        {
            return;
        }

        if (!Player.IsLocal(actorId))
        {
            return;
        }

        UIState.HideActionProgress();
        Player.Local.RefreshPosition();
    }
}