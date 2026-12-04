using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;

public class AbilityWatchtowerMarkForSiege : AbilityBase
{
    public override string Title => IsMarkedForSiege ? "Remove Mark For Siege" : "Mark For Siege";

    private ulong BuildingEntityId { get; set; }

    private BuildingState BuildingState => BuildingState.Get(BuildingEntityId);

    protected override FloatHexTile Target => (FloatHexTile)LocationState.Get(BuildingEntityId).SmallHexTileCoordinates;

    protected override float ActivationRange => 4f;

    private bool IsMarkedForSiege
    {
        get
        {
            BitCraft.Global.EmpirePlayerDataState.TryGet(Player.LocalEntityId, out var empirePlayerDataState);
            var isMarkedForSiege = BitCraft.Global.EmpireNodeSiegeState.TryGet(BuildingEntityId, empirePlayerDataState.EmpireEntityId, out var empireNodeSiegeState);
            return isMarkedForSiege;
        }
    }

    public AbilityWatchtowerMarkForSiege(ulong buildingEntityId)
    {
        BuildingEntityId = buildingEntityId;
    }

    public override bool IsEnabled()
    {
        if (BuildingState == null)
        {
            // Not a building
            return false;
        }

        if (!BitCraft.Global.EmpireNodeState.TryGet(BuildingEntityId, out _))
        {
            // Not a watchtower
            return false;
        }

        if (!BitCraft.Global.EmpirePlayerDataState.TryGet(Player.LocalEntityId, out var empirePlayerDataState))
        {
            // Player not part of an empire
            return false;
        }

        if (!empirePlayerDataState.HasPermission(BitCraft.Global.EmpirePermission.FlagWatchtowerToSiege))
        {
            // Not the permission to flag for siege
            return false;
        }

        return true;
    }


    public override bool Evaluate(out string errorMessage)
    {
        if (!IsEnabled())
        {
            errorMessage = "You can't do that";
            return false;
        }

        BitCraft.Global.EmpirePlayerDataState.TryGet(Player.LocalEntityId, out var empirePlayerDataState);

        BitCraft.Global.EmpireNodeSiegeState.TryGet(BuildingEntityId, empirePlayerDataState.EmpireEntityId, out var empireNodeSiegeState);
        var isSiegeActive = empireNodeSiegeState?.Active ?? false;
        if (isSiegeActive)
        {
            errorMessage = "Watchtower is under siege";
            return false;
        }

        errorMessage = "";
        return true;
    }

    protected override void Execute()
    {
        RequestManager.Shared.EmpireMarkForSiege(BuildingEntityId, !IsMarkedForSiege);
    }

    public override ContextualEntry ToContextual()
    {
        return CreateContextual(priority: -1000);
    }

}