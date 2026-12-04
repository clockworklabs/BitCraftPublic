using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;

public class AbilityCheatMoveBuilding : AbilityBase
{
    public override string Title => $"[GM] Move Building";

    private ulong BuildingEntityId { get; set; }

    protected FloatHexTile _target;
    protected override FloatHexTile Target => _target;

    private BuildingState BuildingState => BuildingState.Get(BuildingEntityId);


    public AbilityCheatMoveBuilding(ulong buildingEntityId, FloatHexTile target)
    {
        BuildingEntityId = buildingEntityId;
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
        CheatModes.MoveBuilding = true;
        ConstructionController.EnterMoveBuildingMode(Target.ParentSmallTile, BuildingEntityId);
#endif
    }
    public override ContextualEntry ToContextual()
    {
        // Above debug options, below everything else
        return CreateContextual(priority: -80);
    }

}