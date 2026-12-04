using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using System.Linq;

public class AbilityPlaceCargo : AbilityBase
{
    public override string Title => "Place Cargo";

    protected FloatHexTile _target;
    protected override FloatHexTile Target => _target;

    protected override float ActivationRange => 0f;

    public AbilityPlaceCargo(FloatHexTile target)
    {
        _target = target;
    }

    public override bool IsEnabled()
    {
        return Player.Local.State.CargoId != 0;
    }

    public override bool Evaluate(out string errorMessage)
    {
        if (!IsEnabled())
        {
            errorMessage = "You can't do that";
            return false;
        }

        var allowedByClaim = ClaimState.CanInteractWithTile(Target.ParentSmallTile, ClaimPermission.Usage);
        if (!allowedByClaim)
        {
            errorMessage = "You don't have permission to place a cargo on this claim";
            return false;
        }

        if (FootprintTileState.TryGetFootprintsOnLocation(Target.ParentSmallTile, out var footprintTiles))
        {
            var hasAnyBlockingBuildingTile = footprintTiles.Any(x => x.FootprintType != FootprintType.Perimeter && x.FootprintType != FootprintType.WalkableResource);
            if (hasAnyBlockingBuildingTile)
            {
                errorMessage = "Can't place cargo there";
                return false;
            }
            // Note: there was some code about footprints inside a building that was removed, it didn't seem necessary with the code above.
        }

        bool isSubmerged = TerrainChunks.IsCellSubmergedOrPartiallySubmerged(Target.ParentSmallTile);
        if (isSubmerged)
        {
            errorMessage = "Can't place cargo in water";
            return false;
        }

        if (Player.Local.IsPassenger)
        {
            errorMessage = "Passengers can't drop cargo";
            return false;
        }

        errorMessage = "";
        return true;
    }
    protected override void Execute()
    {
        RequestManager.Shared.DropCargo();
    }
    public override ContextualEntry ToContextual()
    {
        return CreateContextual(interruptMove: true, showErrorBanner: true, priority: -600);
    }
}