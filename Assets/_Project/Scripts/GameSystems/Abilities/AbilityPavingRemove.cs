using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using System.Collections.Generic;
using System.Linq;

public class AbilityPavingRemove : AbilityBase
{
    public override string Title => $"{{0}} Paving|~{(ClaimTileState.TryGetClaimOnTile(_target.ParentSmallTile) != 0 ? "Collect" : "Destroy")}";

    private FloatHexTile _target;
    protected override FloatHexTile Target => _target;

    protected override float ActivationRange => 1f;

    public AbilityPavingRemove(FloatHexTile target)
    {
        _target = target;
    }

    public override bool IsEnabled()
    {
        if (Player.Local.Deployable != null)
        {
            // No paving in a deployable
            return false;
        }

        if (!PavedTileState.HasElementAtLocation(Target.ParentSmallTile))
        {
            // No paving there
            return false;
        }

        return true;
    }

    public override bool Evaluate(out string errorMessage)
    {
        // Exceptionally, we want the error messages for the !enabled because those operations can still be
        // selected from the build UI even if they are not available.
        if (Player.Local.Deployable != null)
        {
            // No paving in a deployable
            errorMessage = "You cannot remove paving from a deployable";
            return false;
        }

        if (!PavedTileState.HasElementAtLocation(Target.ParentSmallTile))
        {
            // No paving there
            errorMessage = "Tile is not paved";
            return false;
        }

        if (!IsEnabled())
        {
            Log.Error("This case isn't handled in Evaluate");
            errorMessage = "You can't do that";
            return false;
        }

        if (FootprintTileState.TryGetFootprintsOnLocation(Target.ParentSmallTile, out var footprintTiles))
        {
            bool hasAnyBlockingBuildingTile = footprintTiles.Any(x => x.FootprintType != FootprintType.Perimeter && x.FootprintType != FootprintType.WalkableResource);
            if (hasAnyBlockingBuildingTile)
            {
                errorMessage = "Can't remove paving under building";
                return false;
            }
        }

        var canInteract = ClaimState.CanInteractWithTile(Target.ParentSmallTile, ClaimPermission.Build);
        if (!canInteract)
        {
            errorMessage = $"You require build permission to remove paving on a claim";
            return false;
        }

        if (Player.Local.InCombat)
        {
            errorMessage = "Cannot remove paving when fighting";
            return false;
        }

        errorMessage = "";
        return true;
    }

    protected override void Execute()
    {
        RequestManager.Shared.DestroyPavingTile(Target.ParentSmallTile);
    }

    public override ContextualEntry ToContextual()
    {
        return CreateContextual(interruptMove: true, showErrorBanner: true, priority: -310);
    }
}