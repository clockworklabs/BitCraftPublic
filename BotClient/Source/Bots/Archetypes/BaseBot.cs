using BitCraft;
using BitCraft.Spacetime;

namespace BotClient.Bots.Archetypes;

public abstract class BaseBot(BitCraft.Global.DbConnection globalConnection, DbConnection regionConnection, ulong entityId)
{
    protected readonly BotActions BotActions = new(globalConnection, regionConnection, entityId);
    private readonly CancellationTokenSource _cancellationTokenSource = new();

    #region Private Methods

    protected abstract Task RunAsync();
   
    private async Task<bool> TeleportToRandomSpawn()
    {
        var spawns = AppSettings.Instance?.Spawns;
        if (spawns == null || spawns.Length == 0)
        {
            return false;
        }

        var randomSpawn = spawns[Random.Shared.Next(0, spawns.Length)];
        var chunkCoordinates = new ChunkCoordinates(randomSpawn[0], randomSpawn[1], Dimensions.OVERWORLD);
        var destination = BotActions.GetRandomDestination(chunkCoordinates.CenterLargeTile().CenterTile, 6, 30);

        return await BotActions.Teleport(new FloatHexTile(destination));
    }

    private async Task<bool> ActivateRandomCollectibleSet()
    {
        var collectibleSets = AppSettings.Instance?.CollectibleSets;
        if (collectibleSets == null || collectibleSets.Length == 0)
        {
            return false;
        }

        var randomCollectibleSet = collectibleSets[Random.Shared.Next(0, collectibleSets.Length)];

        return await BotActions.ActivateCollectiblesAsync(randomCollectibleSet);
    }

    private async Task<bool> ActivateRandomPet()
    {
        var collectiblePets = AppSettings.Instance?.CollectiblePets;
        if (collectiblePets == null || collectiblePets.Length == 0)
        {
            return false;
        }

        var randomPet = collectiblePets[Random.Shared.Next(0, collectiblePets.Length)];

        return await BotActions.ActivateCollectiblesAsync([randomPet]);
    }

    private async Task<bool> SetRandomUsername()
    {
        if (!regionConnection.Db.PlayerUsernameState.EntityId.Find(entityId)?.Username.Contains("player") ?? false)
        {
            return true;
        }

        return await BotActions.SetUsername(NameGenerator.GenerateUsername());
    }
    
    #endregion

    #region Public Methods

    public async Task InitAsync(bool isNewPlayer, bool hasPet)
    {
        if (isNewPlayer)
        {
            await TeleportToRandomSpawn();
            await ActivateRandomCollectibleSet();
            if (hasPet)
                await ActivateRandomPet();
        }

        await SetRandomUsername();

        BotActions.Init();
    }

    public async Task StartUpdateLoop(TimeSpan duration)
    {
        var endTime = duration == TimeSpan.MaxValue ? DateTime.MaxValue : DateTime.Now + duration;
        
        while (!_cancellationTokenSource.IsCancellationRequested && DateTime.Now < endTime)
        {
            await RunAsync();
            if (regionConnection.IsActive == false)
            {
                break;
            }
        }
    }

    public void StopUpdateLoop() => _cancellationTokenSource.Cancel();

    #endregion
}