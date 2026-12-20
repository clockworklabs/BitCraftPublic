using System.Linq;
using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;

public class AbilityPlaceableInteract : AbilityBase
{
    private readonly ulong _targetEntityId;
    private readonly PlaceableInteractionDesc _placeableInteractionDesc;
    private readonly bool _canDefault;

    private LocationState PlaceableLocation => LocationState.Get(_targetEntityId);

    public override string Title => _placeableInteractionDesc?.VerbPhrase ?? "Interact";
    protected override bool EvaluateBeforePathfinding => true;
    protected override FloatHexTile Target => (FloatHexTile)PlaceableLocation.SmallHexTileCoordinates;
    protected override float ActivationRange => _placeableInteractionDesc?.Range ?? 0f;

    public AbilityPlaceableInteract(ulong targetEntityId, PlaceableInteractionDesc placeableInteractionDesc)
    {
        _targetEntityId = targetEntityId;
        _placeableInteractionDesc = placeableInteractionDesc;
    }

    public override bool IsEnabled() => true;

    public override bool Evaluate(out string errorMessage)
    {
        if (!IsEnabled())
        {
            errorMessage = "You can't do that";
            return false;
        }

        if (Player.Local.IsSwimming)
        {
            errorMessage = $"Can't {{0}} while swimming|~{_placeableInteractionDesc?.VerbPhrase ?? "interact"}";
            return false;
        }

        var inventories = InventoryState.GetNearbyDeployableInventories(Player.Local).Concat(new[] { Player.Local.Inventory, Player.Local.Wallet }).ToArray();
        foreach (var inputStack in _placeableInteractionDesc.ConsumedItemStacks)
        {
            var ownedQuantity = inventories.Sum(x => x.QuantityOf(inputStack.ItemType, inputStack.ItemId));
            if (ownedQuantity < inputStack.Quantity)
            {
                var itemName = inputStack.ItemType == ItemType.Item
                    ? ItemDesc.Get(inputStack.ItemId).Name
                    : CargoDesc.Get(inputStack.ItemId).Name;
                errorMessage = $"Requires {{0}} {{1}} (you have {{2}})|~{inputStack.Quantity}|~{itemName}|~{ownedQuantity}";
                return false;
            }
        }

        errorMessage = "";
        return true;
    }

    protected override void Execute()
    {
        PlayerActionController.Shared.CancelMoveInstant();
        RequestManager.Shared.PlaceableInteract(_targetEntityId, _placeableInteractionDesc);
    }

    public override ContextualEntry ToContextual()
    {
        return CreateContextual(showErrorBanner: true, priority: 1000);
    }
}