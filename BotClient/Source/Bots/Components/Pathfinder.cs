using BitCraft;
using BitCraft.Spacetime;

namespace BotClient.Bots.Components;

public class Pathfinder(DbConnection regionConnection, ulong entityId)
{
    public FloatHexTile LocalFloatCoordinates => _botMovement.LocalFloatCoordinates;

    private readonly BotMovement _botMovement = new(regionConnection);
    private static readonly SemaphoreSlim Semaphore = new(1, 1);

    #region Private Methods

    //Make sure WorldPathfinder's internals uses the right connection and it's done synchronously
    private async Task<WorldPathFinder.PathfindingResult> CallPathfindingFunction(Func<WorldPathFinder.PathfindingResult> function)
    {
        WorldPathFinder.PathfindingResult result;

        await Semaphore.WaitAsync();

        try
        {
            SpacetimeService.conn = regionConnection;
            result = function.Invoke();
        }
        finally
        {
            Semaphore.Release();
        }

        return result;
    }

    private async Task<WorldPathFinder.PathfindingResult> FollowPathToStandNextToFootprint(FloatHexTile origin, List<(SmallHexTile, FootprintType)> footprint)
    {
        var destination = footprint[0].Item1;

        var hitboxTiles = footprint
            .Where((a) => a.Item2 == FootprintType.Hitbox)
            .Select((a) => a.Item1)
            .ToHashSet();
        var targetTiles = hitboxTiles;
        float distanceFromTarget = 1;
        if (targetTiles.Count == 0)
        {
            targetTiles = footprint
                .Where((a) => a.Item2 != FootprintType.Perimeter && a.Item2 != FootprintType.Hitbox) // walkable & walkable resources
                .Select((a) => a.Item1)
                .ToHashSet();
        }

        return await CallPathfindingFunction(() => WorldPathFinder.ShortestPathToOneOfNeighbors(origin, destination, targetTiles, 2, hitboxTiles, distanceFromTarget));
    }

    private async Task MoveAlongPathAsync(WorldPathFinder.PathfindingResult result, bool isRunning)
    {
        var groundSpeed = regionConnection.Db.ParametersDesc.Version.Find(0)!.DefaultSpeed.Find(s => s.SurfaceType == SurfaceType.Ground);
        if (groundSpeed == null)
        {
            Logger.Error("Missing ground default speed in static data.");
            return;
        }

        var characterStatState = regionConnection.Db.CharacterStatsState.EntityId.Find(entityId);
        var baseSpeed = groundSpeed.Speed * characterStatState?.GetStat(CharacterStatType.MovementMultiplier);
        var runningFactor = isRunning ? characterStatState?.GetStat(CharacterStatType.SprintMultiplier) : 1f;
        var speed = baseSpeed * runningFactor;
        var isMoving = true;

        if (speed != null)
        {
            _botMovement.StartLocalMove(result.Path, isRunning, speed.Value, () => isMoving = false);
        }

        while (isMoving)
        {
            _botMovement.UpdateMovement();
            await Task.Delay(20);
        }
    }

    #endregion

    #region Public Methods

    public void Init(ulong entityId, FloatHexTile coord) => _botMovement.Init(entityId, coord);

    public async Task<bool> MoveToDestination(SmallHexTile destination, bool isRunning)
    {
        var origin = _botMovement.LocalFloatCoordinates;
        var result = await CallPathfindingFunction(() => WorldPathFinder.ShortestPath(origin, new FloatHexTile(destination)));

        Logger.Verbose(entityId, result.FoundPathToTarget ? $"Found full path from {origin.ParentSmallTile} to {destination}" : $"Found partial path {origin.ParentSmallTile} to {destination}");
        await MoveAlongPathAsync(result, isRunning);

        return result.FoundPathToTarget;
    }

    public async Task<bool> MoveToFootprint(List<(SmallHexTile, FootprintType)> footprint, bool isRunning)
    {
        if (footprint == null || footprint.Count < 1) return false;
        var origin = _botMovement.LocalFloatCoordinates;
        var destination = footprint[0].Item1;
        var result = await FollowPathToStandNextToFootprint(origin, footprint);

        Logger.Verbose(entityId, result.FoundPathToTarget ? $"Found full path from {origin.ParentSmallTile} to footprint at {destination}" : $"Found partial path {origin.ParentSmallTile} to footprint at {destination}");
        await MoveAlongPathAsync(result, isRunning);

        return result.FoundPathToTarget;
    }

    #endregion
}