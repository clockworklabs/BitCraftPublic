using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using System.Linq;

public class AbilityConvert : AbilityPocketBase
{
    public static event System.Action<UIPocketKey> OnAction;

    private int RecipeId { get; set; }

    public override string Title => ItemConversionRecipeDesc.TryGet(RecipeId, out var recipe) && !string.IsNullOrEmpty(recipe.StringContext) ? recipe.StringContext : "Convert";


    public AbilityConvert(int pocketIndex, ulong owningInventoryEntityId, UIPocketKey.Type pocketType)
    {
        PocketIndex = pocketIndex;
        OwningInventoryEntityId = owningInventoryEntityId;
        PocketType = pocketType;
        UpdateData();
    }

    public override bool IsEnabled()
    {
        // Only show option if conversion can be performed
        return Evaluate(out var _);
    }

    public override bool Evaluate(out string errorMessage)
    {
        if (OwningInventoryEntityId != Player.Local.Inventory.EntityId)
        {
            errorMessage = "You don't carry this item";
            return false;
        }

        var recipe = SpacetimeService.conn.Db.ItemConversionRecipeDesc.Id.Find(RecipeId);
        if (recipe == null)
        {
            errorMessage = "No conversion recipe for that item";
            return false;
        }

        var input = recipe.InputItems.FirstOrDefault(stack => stack.ItemId == ItemId);

        if (input == null)
        {
            errorMessage = "Recipe has no input items";
            return false;
        }

        var quantity = InventoryState.Get(OwningInventoryEntityId)?.GetPocketContents(PocketIndex)?.Quantity ?? 0;
        if (quantity < input.Quantity)
        {
            errorMessage = "You don't have enough items to perform this conversion";
            return false;
        }

        if (Player.Local.IsSwimming)
        {
            errorMessage = "Cannot perform item conversion while swimming";
            return false;
        }

        errorMessage = null;
        return true;
    }

    protected override void Execute()
    {
        OnAction?.Invoke(new UIPocketKey { index = PocketIndex, itemId = ItemId, inventoryEntityId = OwningInventoryEntityId, ownerId = Player.LocalEntityId, type = PocketType });
    }

    public override void RegisterEvents()
    {
        SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdate;
    }

    public override void UnregisterEvents()
    {
        SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdate;
    }

    private void OnInventoryUpdate(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
    {
        if (newValue.EntityId != OwningInventoryEntityId)
        {
            return;
        }
        UpdateData();
    }

    private void UpdateData()
    {
        var recipes = ItemConversionRecipeDesc.GetRecipes((uint)ItemId, IsCargo);
        RecipeId = recipes.Count > 0 ? recipes[0].Id : 0;
        OnUpdated?.Invoke();
    }

    public override ContextualEntry ToContextual()
    {
        return CreateContextual(priority: -500);
    }

}