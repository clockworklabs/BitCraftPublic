using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;

public class AbilityCheatRemovePillarShaping : AbilityBase
{
    public override string Title => $"[GM] Remove Pillar Shaping";

    protected FloatHexTile _target;
    protected override FloatHexTile Target => _target;

    public AbilityCheatRemovePillarShaping(SmallHexTile target)
    {
        _target = (FloatHexTile)target;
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

        if (!PillarShapingState.HasElementAtLocation(Target.ParentLargeTile))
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
        RequestManager.Shared.CheatDestroyPillarShaping(Target.ParentLargeTile);
#endif
    }
    public override ContextualEntry ToContextual()
    {
        // Above debug options, below everything else
        return CreateContextual(priority: -30);
    }

}