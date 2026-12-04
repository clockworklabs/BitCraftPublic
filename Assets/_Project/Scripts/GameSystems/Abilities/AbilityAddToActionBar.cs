using BitCraft.Spacetime;

public class AbilityAddToActionBar : AbilityPocketBase
{
    private readonly AbilityType _abilityType;

    public override string Title => "Add to Action Bar";

    public AbilityAddToActionBar(int itemId)
    {
        ItemId = itemId;
        if (FoodDesc.Get(itemId) != null)
        {
            _abilityType = new AbilityType.Eat(itemId);
        }
        else if (AbilityPlaceablePlace.GetPlaceablePlacementDesc(itemId) != null)
        {
            _abilityType = new AbilityType.PlaceablePlace(itemId);
        }
    }

    public override bool IsEnabled() => _abilityType != null;

    public override bool Evaluate(out string errorMessage)
    {
        if (!IsEnabled())
        {
            errorMessage = "This item cannot be added to the action bar";
            return false;
        }

        errorMessage = null;
        return true;
    }

    protected override void Execute() => RequestManager.Shared.AddAbilityToEmptySlot(_abilityType);
}