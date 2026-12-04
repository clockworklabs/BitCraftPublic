using ApiServer.Config;
using BitCraft.Global;
using Microsoft.Extensions.Options;
using SpacetimeDB;

namespace ApiServer.Services;

public class GlobalModuleService(IOptions<AppSettings> appSettings, ILogger<GlobalModuleService> logger, IHostApplicationLifetime lifetime) : BackgroundService
{
    public DbConnection Connection { get; private set; } = null!;
    public event Action? SubscriptionApplied;

    private readonly ReducerAwaiter<string> _authenticateAwaiter = new(logger);
    private readonly SemaphoreSlim _reducerLock = new(1, 1);

    private static readonly string[] SubscriptionQueries =
    {
        "SELECT * FROM hexite_exchange_entry_desc",
        "SELECT * FROM signed_in_player_state",
        "SELECT * FROM user_state",
        "SELECT * FROM region_sign_in_parameters",
        "SELECT * FROM identity_role",
        "SELECT * FROM collectible_desc",
        "SELECT * FROM premium_item_desc",
        "SELECT * FROM premium_purchase_state",
        "SELECT * FROM minimum_client_version"
    };

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        Connection = CreateConnection();
        Connection.Reducers.OnAuthenticate += (ctx, identity) => _authenticateAwaiter.OnEvent(identity, ctx.IsSuccessful(logger));

        while (!stoppingToken.IsCancellationRequested)
        {
            Connection.FrameTick();
            await Task.Delay(100, stoppingToken);
        }

        Connection.Disconnect();
    }

    private DbConnection CreateConnection() => DbConnection.Builder()
        .WithUri(appSettings.Value.GlobalModuleUri!)
        .WithDatabaseName(appSettings.Value.GlobalModuleName!)
        .WithToken(appSettings.Value.GlobalModuleAuthToken)
        .OnConnect((dbConnection, identity, _) =>
        {
            logger.LogInformation($"Connected to global module as {identity}, subscribing...");

            dbConnection.SubscriptionBuilder()
                .OnApplied(_ =>
                {
                    logger.LogInformation("Subscribed to global module");
                    SubscriptionApplied?.Invoke();
                })
                .OnError((_, exception) =>
                {
                    logger.LogError(exception, "Failed to subscribe to global module, exiting...");
                    lifetime.StopApplication();
                })
                .Subscribe(SubscriptionQueries);
        })
        .OnConnectError(exception =>
        {
            logger.LogError(exception, "Failed to connect to global module, exiting...");
            lifetime.StopApplication();
        })
        .OnDisconnect((conn, exception) =>
        {
            logger.LogError(exception, "Disconnected from global module, exiting...");
            lifetime.StopApplication();
        })
        .Build();
    
    public Task<IResult> GetConnectionInfo() => Task.FromResult(Results.Ok(new
    {
        Uri = appSettings.Value.GlobalModuleUri,
        Name = appSettings.Value.GlobalModuleName
    }));

    public async Task<bool> AuthenticateAsync(string identity)
    {
        await _reducerLock.WaitAsync();

        try
        {
            Connection.Reducers.Authenticate(identity);
        }
        catch (Exception e)
        {
            logger.LogError(e, "Exception while authenticating user");
            Environment.Exit(1);
            throw;
        }
        finally
        {
            _reducerLock.Release();
        }

        return await _authenticateAwaiter.AwaitAsync(identity);
    }

    public async Task SetRoleAsync(string identity, Role role)
    {
        await _reducerLock.WaitAsync();

        try
        {
            Connection.Reducers.SetRoleForIdentity(identity, role);
        }
        finally
        {
            _reducerLock.Release();
        }
    }

    public bool HasRole(string identity, Role role)
    {
        var identityRole = Connection.Db.IdentityRole.Identity.Find(Identity.FromHexString(identity));
        if (identityRole == null)
        {
            return false;
        }

        return (int)identityRole.Role >= (int)role;
    }
}
