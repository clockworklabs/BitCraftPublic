using BitCraft;
using BitCraft.Global;
using Microsoft.Extensions.Configuration;
using WorldMapClient.Source.Lib.Utils;
using WorldMapClientCommon.Config;
using WorldMapClientCommon.Source.SpacetimeDB;
using WorldMapClientCommon.Source.WorldMap;
using WorldMapClientCommon.Source.WorldMap.AreaLabels;
using WorldMapClientCommon.Source.WorldMap.Mappers;
using WorldMapClientCommon.Source.WorldMap.Utilities;

namespace EmpireMapperClient;

internal static class Program
{
    private static readonly SpacetimeDBNetworkManager _spacetimeDbNetworkManager = new();


    public static List<WorldMapperController> WorldMapperControllers = [];

    private static object LockObject = new object();

    public static void Main(string[] args)
    {
        AppSettings.Instance = new AppSettings();
        BindAppSettings(GetConfiguration(args));
        FontManager.InitializeFonts();

        Logger.Info("Starting World Map Client ...");

        CreateAndInitializeMapControllers();

        Metrics.Init(12032);

        while (true)
        {
            _spacetimeDbNetworkManager.Update();

            UpdateWorldMapControllers();

            Thread.Sleep(100);
        }
    }

    private static async void CreateAndInitializeMapControllers()
    {
        await ConnectToGlobal();
    }

    private static async Task ConnectToGlobal()
    {
        var globalLoginManager = new LoginManager(AppSettings.Instance.GlobalServer, AppSettings.Instance.GlobalModule, _spacetimeDbNetworkManager);
        var subscriptions = new[] {
            "SELECT * FROM region_connection_info",
            "SELECT * FROM world_region_state",
            "SELECT * FROM empire_state",
            "SELECT * FROM empire_emblem_state",
            "SELECT * FROM empire_settlement_state",
            "SELECT * FROM empire_chunk_state",           // Needs to be global for map
        };
        var (globalConnection, identity, authToken) = await globalLoginManager.ConnectGlobal(AppSettings.Instance.AuthToken);

        SpacetimeService.GlobalConnection = globalConnection;

        var subscribed = false;
        globalConnection?.SubscriptionBuilder().OnApplied(_ =>
                        {
                            RegisterGlobalHandlers();

                            //note: only need 1 now since we combine all in Enumerator
                            var worldMapperController =
                                new WorldMapperController();
                            WorldMapperControllers.Add(worldMapperController);
                            subscribed = true;
                        })
                        .OnError((context, exception) => Logger.Error($"Failed to subscribe"))
                        .Subscribe(subscriptions);

        while (!subscribed)
        {
            await Task.Delay(25);
        }

        var regionCount = globalConnection.Db.RegionConnectionInfo.Count;
        var worldMapperController = WorldMapperControllers[0];
        var connectedCount = 0;
        foreach (var regionConnectionInfo in globalConnection.Db.RegionConnectionInfo.Iter())
        {
            Logger.Info(
                $"Region connection info {regionConnectionInfo.Id} - {regionConnectionInfo.Host} - {regionConnectionInfo.Module}");
            LoginToRegion(worldMapperController, regionConnectionInfo.Id, regionConnectionInfo.Host,
                regionConnectionInfo.Module, ()=> { lock (LockObject) connectedCount++; });
        }

        while (connectedCount < regionCount)
        {
            await Task.Delay(25);
        }
        
        //set dimension
        Dimensions.SetCurrentDimension(SpacetimeService.Connections
                                           .Select(x => x.Value.Db.DimensionDescriptionState.DimensionId.Find(Dimensions.OVERWORLD))
                                           .FirstOrDefault(y => y != null));

        //empire
        var empireMapper = new EmpireMapper(AppSettings.Instance.EmpireMapperSettings);
        empireMapper.Init();
        worldMapperController.AddEmpireMapper(empireMapper);
        worldMapperController.Initialize();
    }

    private static void UpdateWorldMapControllers()
    {
        foreach (var worldMapperController in WorldMapperControllers)
        {
            worldMapperController.Update();
        }
    }

    private static async void LoginToRegion(WorldMapperController worldMapperController, ushort regionId,
        string server, string module, Action callback)
    {
        try
        {
            var loginManager = new LoginManager(server, module, _spacetimeDbNetworkManager);

            var subscriptions = new List<string>()
            {
                "SELECT * FROM exploration_chunks_state",
                "SELECT * FROM terrain_chunk_state",
                "SELECT * FROM dimension_description_state",
                "SELECT * FROM world_region_name_state",
                "SELECT * FROM world_region_state",
                "SELECT * FROM building_state",
                "SELECT * FROM building_nickname_state",
                "SELECT * FROM globals",
                "SELECT * FROM claim_state",
                "SELECT * FROM claim_local_state",
                "SELECT * FROM dimension_network_state",
                "SELECT * FROM empire_color_desc",
            };

            var (newConnection, identity, authToken) = await loginManager.Connect(AppSettings.Instance.AuthToken);

            SpacetimeService.AddConnection(regionId, newConnection);

            var subscribed = false;
            newConnection?.SubscriptionBuilder().OnApplied(_ => subscribed = true)
                      .OnError((context, exception) => Logger.Error($"Failed to subscribe"))
                      .Subscribe(subscriptions.ToArray());
            while (!subscribed)
            {
                await Task.Delay(25);
            }
            
            OnSubscriptionsFinished(worldMapperController, newConnection, callback);
        }
        catch (Exception e)
        {
            Logger.Error($"Error on login {e}");
        }
    }

    private static void OnSubscriptionsFinished(WorldMapperController worldMapperController,
        BitCraft.Spacetime.DbConnection? newConnection, Action callback)
    {
        // Logger.Info($"Finished subscribing for connection {newConnection.ConnectionId} . . .");
        callback?.Invoke();
    }
    
    private static async Task<SubscriptionHandle> Subscribe(DbConnection conn, string[] subscriptions)
    {
        var subscribed = false;
        var handle = conn.SubscriptionBuilder()
                         .OnApplied(_ => subscribed = true)
                         .Subscribe(subscriptions);

        while (!subscribed)
        {
            await Task.Delay(25);
        }

        return handle;
    }

    private static void RegisterGlobalHandlers()
    {
        
    }

    public static IConfiguration GetConfiguration(string[] args)
    {
        return ConfigUtilities.GetConfiguration(args, BindAppSettings);
    }


    private static void BindAppSettings(IConfiguration configuration)
    {
        configuration.Bind(AppSettings.Instance);

        foreach (var worldMapperController in WorldMapperControllers)
        {
            worldMapperController.OnDirtySettings();
        }
    }
}