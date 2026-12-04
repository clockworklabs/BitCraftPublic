using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;

public class AbilityCheatTerraformUp : AbilityBase
{
    public override string Title => $"[GM] Terraform Up";

    protected FloatHexTile _target;
    protected override FloatHexTile Target => _target;

    public AbilityCheatTerraformUp(LargeHexTile target)
    {
        _target = (FloatHexTile)target.CenterTile;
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
        RequestManager.Shared.CheatTerraform(Target.ParentLargeTile, 1);
#endif
    }
    public override ContextualEntry ToContextual()
    {
        // Above debug options, below everything else
        return CreateContextual(priority: -90);
    }


}