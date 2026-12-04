using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;

public class AbilityCheatDeconstructBuilding : AbilityBase
{
    public override string Title => $"[GM] Deconstruct {BuildingState?.Description.Name} !!!";

    private ulong BuildingEntityId { get; set; }
    private BuildingState BuildingState => BuildingState.Get(BuildingEntityId);


    public AbilityCheatDeconstructBuilding(ulong buildingEntityId)
    {
        BuildingEntityId = buildingEntityId;
    }

    public override bool IsEnabled()
    {
#if BITCRAFT_PRODUCTION
        return false;
#else
        if (CheatModes.IsGameMaster == false)
        {
            return false;
        }

        if (BuildingState == null)
        {
            // Not a building
            return false;
        }

        return true;
#endif
    }


    public override bool Evaluate(out string errorMessage)
    {
        errorMessage = "";
#if BITCRAFT_PRODUCTION
        return false;
#else
        if (!IsEnabled())
        {
            return false;
        }

        return true;
#endif
    }

    protected override void Execute()
    {
#if !BITCRAFT_PRODUCTION
        RequestManager.Shared.CheatRemoveEntityBuilding(BuildingEntityId);
#endif
    }
    public override ContextualEntry ToContextual()
    {
        // Above debug options, below everything else
        return CreateContextual(priority: -70);
    }

}