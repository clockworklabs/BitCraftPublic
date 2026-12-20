using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;

public class AbilityClimb : AbilityBase
{
    public override string Title => $"Climb {{0}}|~{(ElevationDelta >= 0 ? "Up" : "Down")}";

    private LargeHexTile TargetedTile { get; set; }
    private HexDirection TargetedSide { get; set; }

    protected override float ActivationRange => 0.1f;
    protected override FloatHexTile Target
    {
        get
        {
            var startTile = Player.Local.LargeHexTileCoordinates;
            var endTile = DestinationTiles.HasValue ? DestinationTiles.Value.Item1.ParentLargeTile : startTile;
            ClimbController.GetClimbingFloatTiles(startTile, endTile, ElevationDelta, out var start, out var end, out var climbType);
            return start;
        }
    }


    public int ElevationDelta
    {
        get
        {
            var destinationTiles = DestinationTiles;
            if (destinationTiles == null)
            {
                return 0;
            }

            var startElevation = TerrainChunks.PlayerSurfaceElevationInt(Player.Local.LargeHexTileCoordinates);
            var targetElevation = TerrainChunks.PlayerSurfaceElevationInt(DestinationTiles.Value.Item2);

            return targetElevation - startElevation;
        }
    }

    /// <summary>
    /// (SmallHexTile) => Small connecting tile on the Destination Large Tile
    /// (LargeHexTile) => Destination Large Tile
    /// </summary>
    public (SmallHexTile, LargeHexTile)? DestinationTiles
    {
        get
        {
            var playerLargeTile = Player.Local.LocalFloatCoordinates.ParentLargeTile;

            var tileA = TargetedTile.CenterTile.Neighbor(TargetedSide);
            var tileB = tileA.Neighbor(TargetedSide);
            var tileALarge = TargetedTile;
            var tileBLarge = tileALarge.Neighbor(TargetedSide);

            // We have to be standing on one of the two large tiles that the cliff separates.
            var startTile = Player.Local.LocalFloatCoordinates.ParentSmallTile;
            var startLargeTile = playerLargeTile;

            if (tileALarge == playerLargeTile)
            {
                return (tileB, tileBLarge);
            }
            else if (tileBLarge == playerLargeTile)
            {
                return (tileA, tileALarge);
            }
            return null;
        }
    }

    public AbilityClimb(LargeHexTile targetedTile, HexDirection targetedSide)
    {
        TargetedTile = targetedTile;
        TargetedSide = targetedSide;
    }

    public override bool IsEnabled()
    {
        if (LocalPlayerAction.BlockMovement)
        {
            return false;
        }

        var playerLargeTile = Player.Local.LocalFloatCoordinates.ParentLargeTile;
        var destinationTiles = DestinationTiles;
        if (destinationTiles == null)
        {
            return false;
        }
        var (destinationTile, destinationLargeTile) = destinationTiles.Value;

        if (TerrainChunks.IsCellSubmerged(playerLargeTile) &&
            TerrainChunks.IsCellSubmerged(destinationLargeTile))
        {
            // cannot climb from water to 
            return false;
        }

        if (!ClimbController.ShouldClimb(ElevationDelta))
        {
            // Not climbable, likely height is too small
            return false;
        }

        if (FootprintTileState.TryGetFootprintsOnLocation(Target.ParentSmallTile, out var startFootprints))
        {
            foreach (var footprint in startFootprints)
            {
                if (footprint.FootprintType == FootprintType.Hitbox)
                {
                    // Small tile located at the climb start point is blocked
                    return false;
                }
            }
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

        var destinationTiles = DestinationTiles;
        var (destinationTile, destinationLargeTile) = destinationTiles.Value;
        if (FootprintTileState.TryGetFootprintsOnLocation(destinationTile, out var destFootprints))
        {
            foreach (var footprint in destFootprints)
            {
                if (footprint.FootprintType == FootprintType.Hitbox)
                {
                    errorMessage = $"The destination tile is blocked";
                    return false;
                }
            }
        }

        var staminaRequirement = ClimbController.GetStaminaCost(ElevationDelta);
        if (Player.Local.State.Stamina < staminaRequirement)
        {
            errorMessage = $"Need {{0}} stamina to climb this cliff|~{staminaRequirement}";
            return false;
        }

        var minClimbProficiency = ClimbController.GetMinClimbProficiency(ElevationDelta);
        var climbProficiency = SpacetimeService.conn.Db.CharacterStatsState.EntityId.Find(Player.LocalEntityId)?.GetStat(CharacterStatType.ClimbProficiency) ?? 0f;
        if (climbProficiency < minClimbProficiency)
        {
            errorMessage = $"Need {{0}} climb proficiency|~{minClimbProficiency}";
            return false;
        }

        errorMessage = "";
        return true;
    }

    protected override void Execute()
    {
        var startTile = Player.Local.LargeHexTileCoordinates;
        var endTile = DestinationTiles.HasValue ? DestinationTiles.Value.Item1.ParentLargeTile : startTile;
        ClimbController.GetClimbingFloatTiles(startTile, endTile, ElevationDelta, out var start, out var end, out var climbType);

        RequestManager.Shared.Climb(start, end, climbType);
        QuickClimbController.EnableCliffUpdate(false);
    }

    public override ContextualEntry ToContextual()
    {
        return CreateContextual(interruptMove: true, showErrorBanner: true, priority: 1000);
    }
}