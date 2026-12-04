using BotClient.Bots.Archetypes;
using BotClient.SignIn;

namespace BotClient.Bots;

public class BotManager(SignInManager signInManager)
{
    #region Private Methods

    private void CreateBots(Archetype archetype, int count)
    {
        if (count == 0)
        {
            return;
        }

        Logger.Info($"Creating {count} {archetype}s");

        for (var i = 0; i < count; i++)
        {
            CreateBot(archetype, i);
        }
    }

    private async void CreateBot(Archetype archetype, int index)
    {
        try
        {
            Logger.Info($"Creating {archetype} #{index + 1}");

            var (globalConnection, regionConnection, entityId, isNewPlayer) = await signInManager.SignIn($"{archetype}{index}");
            if (regionConnection == null && entityId == 0)
            {
                Logger.Info($"SignIn failed for {archetype} #{index + 1}");
                return;
            }

            var botSubscriptions = new BotSubscriptions(globalConnection, regionConnection, entityId);
            if (!await botSubscriptions.InitAsync())
            {
                return;
            }

            var duration = GetRandomConnectionDuration();
            BaseBot bot = archetype switch
            {
                Archetype.Wanderer => new Wanderer(globalConnection, regionConnection, entityId),
                Archetype.Gatherer => new Gatherer(globalConnection, regionConnection, entityId),
                Archetype.Crafter => new Crafter(globalConnection, regionConnection, entityId),
                Archetype.WildernessBuilder => new WildernessBuilder(globalConnection, regionConnection, entityId),
                Archetype.CirclePaver => new CirclePaver(globalConnection, regionConnection, entityId),
                Archetype.WaystoneTeleporter => new WaystoneTeleporter(globalConnection, regionConnection, entityId),
                Archetype.TownWanderer => new TownWanderer(globalConnection, regionConnection, entityId),
                _ => throw new ArgumentOutOfRangeException(nameof(archetype), archetype, "Unhandled enum value")
            };

            Logger.Info($"{archetype} #{index + 1} with entityId: {entityId} will run for: {duration}");
            await bot.InitAsync(isNewPlayer, false);
            await bot.StartUpdateLoop(duration);

            Logger.Info($"Disconnecting {archetype} #{index + 1}");
            botSubscriptions.Dispose();
            globalConnection.Disconnect();
            regionConnection!.Disconnect();

            if (AppSettings.Instance.ReconnectDelaySeconds < 0)
            {
                return;
            }

            await Task.Delay(TimeSpan.FromSeconds(AppSettings.Instance.ReconnectDelaySeconds));
            CreateBot(archetype, index);
        }
        catch (Exception exception)
        {
            Logger.Error(exception.ToString());
        }
    }

    private static TimeSpan GetRandomConnectionDuration()
    {
        var min = AppSettings.Instance.MinConnectionDurationSeconds;
        var max = AppSettings.Instance.MaxConnectionDurationSeconds;

        if (min < 0 || max < 0)
        {
            return TimeSpan.MaxValue;
        }

        return TimeSpan.FromSeconds(Random.Shared.Next(min, max + 1));
    }

    #endregion

    #region Public Methods

    public void CreateBots()
    {
        CreateBots(Archetype.Wanderer, AppSettings.Instance.WandererCount);
        CreateBots(Archetype.Gatherer, AppSettings.Instance.GathererCount);
        CreateBots(Archetype.Crafter, AppSettings.Instance.CrafterCount);
        CreateBots(Archetype.WildernessBuilder, AppSettings.Instance.WildernessBuilderCount);
        CreateBots(Archetype.CirclePaver, AppSettings.Instance.CirclePaverCount);
        CreateBots(Archetype.WaystoneTeleporter, AppSettings.Instance.WaystoneTeleporterCount);
        //CreateBots(Archetype.TownWanderer, 0);
    }

    #endregion
}