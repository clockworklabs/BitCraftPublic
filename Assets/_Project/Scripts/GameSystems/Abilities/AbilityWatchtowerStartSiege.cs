using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;

public class AbilityWatchtowerStartSiege : AbilityBase
{
    public override string Title => "Begin Siege";

    private ulong BuildingEntityId { get; set; }

    private BuildingState BuildingState => BuildingState.Get(BuildingEntityId);

    protected override FloatHexTile Target => (FloatHexTile)LocationState.Get(BuildingEntityId).SmallHexTileCoordinates;

    protected override float ActivationRange => 18f;

    public AbilityWatchtowerStartSiege(ulong buildingEntityId)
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

        if (!BitCraft.Global.EmpireNodeSiegeState.TryGet(BuildingEntityId, empirePlayerDataState.EmpireEntityId, out var empireNodeSiegeState))
        {
            errorMessage = "Must be marked for siege first";
            return false;
        }

        var isSiegeActive = empireNodeSiegeState?.Active ?? false;
        if (isSiegeActive)
        {
            errorMessage = "Watchtower is already under siege";
            return false;
        }

        if (EmpireSuppliesDesc.Get(Player.Local.State.CargoId) == null)
        {
            bool foundCapsule = false;
            var nearbyDeployableInventories = InventoryState.GetNearbyDeployableInventories(Player.Local, BuildingState);
            foreach (var inv in nearbyDeployableInventories)
            {
                foreach (var pocket in inv.Pockets)
                {
                    foundCapsule |= EmpireSuppliesDesc.Get(pocket.Contents?.ItemId ?? 0) != null && pocket?.Contents.ItemType == ItemType.Cargo;
                }
            }

            if (!foundCapsule)
            {
                errorMessage = "You need a hexite capsule to start a siege";
                return false;
            }
        }

        errorMessage = "";
        return true;
    }

    protected override void Execute()
    {
        RequestManager.Shared.StartSiege(BuildingEntityId);
    }

    public override ContextualEntry ToContextual()
    {
        return CreateContextual(priority: -1010);
    }
}