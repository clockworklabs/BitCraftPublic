using BotClient.Bots;
using BotClient.SignIn;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Primitives;

namespace BotClient;

internal static class Program
{
    public static void Main(string[] args)
    {
        AppSettings.Instance = new AppSettings();
        BindAppSettings(GetConfiguration(args));

        Logger.Info("Starting BotClient...");

        var spacetimeDbNetworkManager = new SpacetimeDBNetworkManager();
        var signInManager = new SignInManager(spacetimeDbNetworkManager, AppSettings.Instance);
        var botManager = new BotManager(signInManager);
        botManager.CreateBots();

        while (true)
        {
            spacetimeDbNetworkManager.Update();

            Thread.Sleep(100);
        }
    }

    private static IConfiguration GetConfiguration(string[] args)
    {
        var baseConfig = new ConfigurationBuilder()
            .SetBasePath($"{AppContext.BaseDirectory}/Config")
            .AddJsonFile($"appsettings.json", optional: false, reloadOnChange: true)
            .AddEnvironmentVariables()
            .AddCommandLine(args)
            .Build();

        var environment = baseConfig["Environment"];
        var fullConfig = new ConfigurationBuilder()
            .SetBasePath($"{AppContext.BaseDirectory}/Config")
            .AddJsonFile($"appsettings.json", optional: false, reloadOnChange: true)
            .AddJsonFile($"appsettings.{environment}.json", optional: true, reloadOnChange: true)
            .AddEnvironmentVariables()
            .AddCommandLine(args)
            .Build();

        ChangeToken.OnChange(
            () => fullConfig.GetReloadToken(),
            () => BindAppSettings(fullConfig)
        );

        return fullConfig;
    }

    private static void BindAppSettings(IConfiguration configuration)
    {
        var instance = new AppSettings();
        configuration.Bind(instance);
        AppSettings.Instance = instance;
    }
}