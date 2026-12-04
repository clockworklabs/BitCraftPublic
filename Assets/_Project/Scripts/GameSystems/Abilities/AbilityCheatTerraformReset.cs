using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;

public class AbilityCheatTerraformReset : AbilityBase
{
    public override string Title => $"[GM] Reset elevation";

    protected FloatHexTile _target;
    protected override FloatHexTile Target => _target;

    public AbilityCheatTerraformReset(LargeHexTile target)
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

        var tc = TerrainChunks.GetTerrainChunk(Target.ChunkCoordinates);
        if (tc == null)
        {
            return false;
        }
        var index = tc.GetIndex(Target.ParentLargeTile);
        return tc.Elevations[index] != tc.OriginalElevations[index];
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
        var tc = TerrainChunks.GetTerrainChunk(Target.ChunkCoordinates);
        var index = tc.GetIndex(Target.ParentLargeTile);
        RequestManager.Shared.CheatTerraform(Target.ParentLargeTile, tc.OriginalElevations[index] - tc.Elevations[index]);
#endif
    }
    public override ContextualEntry ToContextual()
    {
        // Above debug options, below everything else
        return CreateContextual(priority: -95);
    }


}