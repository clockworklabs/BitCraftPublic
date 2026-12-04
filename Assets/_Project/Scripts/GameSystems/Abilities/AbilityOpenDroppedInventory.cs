using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;

public class AbilityOpenDroppedInventory : AbilityBase
{
    public override string Title => "View Dropped Items";

    protected FloatHexTile _target;
    protected override FloatHexTile Target => (FloatHexTile)LocationState.Get(DroppedInventoryEntityId).SmallHexTileCoordinates;
    protected override float ActivationRange => 1;
    private ulong DroppedInventoryEntityId { get; set; }
    private DroppedInventoryState DroppedInventoryState => DroppedInventoryState.Get(DroppedInventoryEntityId);

    public AbilityOpenDroppedInventory(ulong droppedInventoryEntityId)
    {
        DroppedInventoryEntityId = droppedInventoryEntityId;
    }

    public override bool IsEnabled()
    {
        if (DroppedInventoryState == null)
        {
            // Not a dropped inventory
            return false;
        }

        var vem = MainSceneController.Shared.VisibleEntityManager;
        if (!vem.DroppedInventories.TryGetValue(DroppedInventoryEntityId, out var droppedInventory))
        {
            // Not visible
            return false;
        }

        if (!droppedInventory.CanInteractWith())
        {
            // Cannot interact with
            return false;
        }

        return true;
    }

    public override bool Evaluate(out string errorMessage)
    {
        if (!IsEnabled())
        {
            errorMessage = "You can't do that";
            return false;
        }

        errorMessage = "";
        return true;
    }
    protected override void Execute()
    {
        PlayerActionController.Shared.CancelMoveInstant();
        UIState.OpenInterior(DroppedInventoryEntityId);
    }
    public override ContextualEntry ToContextual()
    {
        return CreateContextual(interruptMove: true, showErrorBanner: true, priority: 1010);
    }

}