using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using System.Linq;

public class AbilityPavingAdd : AbilityBase
{
    public override string Title => $"Add Paving";  // Not showing this

    private FloatHexTile _target;
    protected override FloatHexTile Target => _target;

    protected override float ActivationRange => Cheat ? float.MaxValue : 1f;

    private int PavementId { get; set; }
    private bool Cheat { get; set; }

    public AbilityPavingAdd(FloatHexTile target, int pavementId, bool cheat = false)
    {
        _target = target;
        PavementId = pavementId;
#if !BITCRAFT_PRODUCTION
        Cheat = cheat;
#endif
    }

    public override bool IsEnabled()
    {
        if (Player.Local.Dimension != Dimensions.OVERWORLD)
        {
            return false;
        }
        return true;
    }

    public override bool Evaluate(out string errorMessage)
    {
        // Exceptionally, all the error messages need to return an error message since this is created from
        // the build window and the pavement options are always visible (therefore IsEnable always return true)

        if (!Cheat)
        {
            if (Player.Local.Deployable != null)
            {
                // No paving in a deployable
                errorMessage = "You cannot add paving from a deployable";
                return false;
            }

            if (!Discovery.DiscoveredAnyPaving())
            {
                errorMessage = "No paving recipes discovered";
            }

            if (FootprintTileState.TryGetFootprintsOnLocation(Target.ParentSmallTile, out var footprintTiles))
            {
                if (footprintTiles.Any(x => { var res = SpacetimeService.conn.Db.ResourceState.EntityId.Find(x.OwnerEntityId); return res != null && !res.Resource.Flattenable; }))
                {
                    errorMessage = "Can't pave over that resource";
                    return false;
                }
            }
            else if (!FootprintRenderer.IsValidBiome(Target.ParentSmallTile))
            {
                errorMessage = "Can't pave in this biome";
                return false;
            }

            if (Player.Local.InCombat)
            {
                errorMessage = "Cannot add paving when fighting";
                return false;
            }

        }

        if (PavedTileState.TryGetComponentAtLocation(Target.ParentSmallTile, out var pavement))
        {
            if (pavement.TileTypeId == PavementId)
            {
                errorMessage = "Already has this pavement type";
                return false;
            }
        }

        if (Target.ParentSmallTile.IsSlantedCorner())
        {
            errorMessage = "Only flat ground can be paved";
            return false;
        }

        if (FloatingPlatformDesc.GetPlatformsAt(Target.ParentSmallTile).Any())
        {
            errorMessage = "Can't pave on a floating platform";
            return false;
        }

        if (TerrainChunks.IsCellSubmergedOrPartiallySubmerged(Target.ParentSmallTile))
        {
            errorMessage = "Can't pave underwater";
            return false;
        }

        errorMessage = "";
        return true;
    }

    protected override void Execute()
    {
#if !BITCRAFT_PRODUCTION
        if (Cheat)
        {
            RequestManager.Shared.CheatPaveTile(Target.ParentSmallTile, PavementId);
            return;
        }
#endif
        RequestManager.Shared.PaveTile(Target.ParentSmallTile, PavementId);
    }

    public override ContextualEntry ToContextual()
    {
        return CreateContextual(interruptMove: true, showErrorBanner: true, priority: -310);
    }
}