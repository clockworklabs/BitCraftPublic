using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;

public class AbilityCheatRemovePaving : AbilityBase
{
    public override string Title => $"[GM] Remove Paving";

    protected FloatHexTile _target;
    protected override FloatHexTile Target => _target;

    public AbilityCheatRemovePaving(FloatHexTile target)
    {
        _target = target;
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

        if (!PavedTileState.HasElementAtLocation(Target.ParentSmallTile))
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
        RequestManager.Shared.CheatDestroyPaving(Target.ParentSmallTile);
#endif
    }
    public override ContextualEntry ToContextual()
    {
        // Above debug options, below everything else
        return CreateContextual(priority: -40);
    }

}