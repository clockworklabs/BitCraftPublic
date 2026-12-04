using BitCraft;
using BitCraft.UI.Randy;

public class AbilityCheatPlaceBuilding : AbilityBase
{
    public override string Title => $"[GM] Place Building";


    public AbilityCheatPlaceBuilding()
    {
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
        CheatModes.PlaceBuilding =
            true; // this will be set to false when building has been placed or the build window is closed
        ConstructionController.EnterConstructionMode(); // same as HotkeysActions.ToggleBuild()
#endif
    }
    public override ContextualEntry ToContextual()
    {
        // Above debug options, below everything else
        return CreateContextual(priority: -130);
    }

}