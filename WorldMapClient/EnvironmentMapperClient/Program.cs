using BitCraft;
using BitCraft.Spacetime;
using Microsoft.Extensions.Configuration;
using WorldMapClient.Source.Lib.Utils;
using WorldMapClientCommon.Config;
using WorldMapClientCommon.Source.SpacetimeDB;
using WorldMapClientCommon.Source.WorldMap;
using WorldMapClientCommon.Source.WorldMap.AreaLabels;
using WorldMapClientCommon.Source.WorldMap.Mappers;
using WorldMapClientCommon.Source.WorldMap.Utilities;
using DbConnection = BitCraft.Spacetime.DbConnection;

namespace EnvironmentMapperClient;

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

        Metrics.Init(12031);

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

        //terrain
        var terrainMapper = new TerrainMapper(AppSettings.Instance.TerrainMapperSettings);
        terrainMapper.Init();
        worldMapperController.AddTerrainMapper(terrainMapper);
        
        //resource
        var resourceMapper = new ResourceMapper(AppSettings.Instance.ResourceMapperSettings);
        resourceMapper.Init();
        worldMapperController.AddResourceMapper(resourceMapper);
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
                "SELECT * FROM resource_desc",
                "SELECT * FROM world_region_name_state",
                "SELECT * FROM world_region_state",
                "SELECT * FROM globals",
                "SELECT * FROM dimension_network_state",
            };

            if (AppSettings.Instance.ResourceMapperSettings.DisplayTerrainIcons)
            {
                subscriptions.Add("SELECT * FROM resource_state");
            }

            var (newConnection, identity, authToken) = await loginManager.Connect(AppSettings.Instance.AuthToken);

            SpacetimeService.AddConnection(regionId, newConnection);
            RegisterHandlers(newConnection);

            var subscribed = false;
            newConnection?.SubscriptionBuilder().OnApplied(_ => { subscribed = true; Console.WriteLine("Subscribed to " + regionId); })
                      .OnError((context, exception) => Logger.Error($"Failed to subscribe"))
                      .Subscribe(subscriptions.ToArray());
            while (!subscribed)
            {
                await Task.Delay(25);
            }
            
            await SubscribeIncremental(regionId, newConnection);

            OnSubscriptionsFinished(worldMapperController, newConnection, callback);
        }
        catch (Exception e)
        {
            Logger.Error($"Error on login {e}");
        }
    }

    private static async Task SubscribeIncremental(ushort regionId, DbConnection newConnection)
    {
        try
        {
            if (AppSettings.Instance.ResourceMapperSettings.DisplayTerrainIcons)
            {
                await SubscribeToLocations(regionId, newConnection);
            }
        }
        catch (Exception e)
        {
            Logger.Error($"Error on subscribe incremental {e}");
        }
    }

    private static void OnSubscriptionsFinished(WorldMapperController worldMapperController,
        DbConnection newConnection, Action callback)
    {
        // Logger.Info($"Finished subscribing for connection {newConnection.ConnectionId} . . .");
        callback?.Invoke();
    }
    
    private static async Task SubscribeToLocations(ushort regionId, DbConnection conn)
    {
        var regionState = conn.Db.WorldRegionState.Id.Find(0);
        if (regionState == null)
        {
            // Logger.Error($"Region state not found for connection {conn.ConnectionId}");
            return;
        }
        // Logger.Info($"Subscribing to locations for connection {conn.ConnectionId}. . .");

        var tasks = new List<Task>();
        var chunkCount = 0;
        var numberOfChunksPerQuery = AppSettings.Instance.ResourceMapperSettings.ChunksPerQuery_Locations;

        for (var chunkX = regionState.RegionMinChunkX; chunkX < regionState.RegionMinChunkX + regionState.RegionWidthChunks; ++chunkX)
        {
            for (var chunkZ = regionState.RegionMinChunkZ; chunkZ < regionState.RegionMinChunkZ + regionState.RegionHeightChunks; ++chunkZ)
            {
                var chunkCoordinates = new ChunkCoordinates((short)chunkX, (short)chunkZ, Dimensions.OVERWORLD);
                var chunkIndex = chunkCoordinates.ChunkIndex;
                // Logger.Info($"Subscribing to chunk {chunkIndex} . . .");
                tasks.Add(Subscribe(conn, [
                    $"""
                                             SELECT location_state.* 
                                             FROM location_state 
                                             JOIN resource_state ON location_state.entity_id = resource_state.entity_id 
                                             WHERE location_state.chunk_index = {chunkIndex}
                     """
                ]));           
                chunkCount++;

                if (chunkCount < numberOfChunksPerQuery) continue;
                
                await Task.WhenAll(tasks);
                tasks.Clear();
                chunkCount = 0;
            }
        }
        
        // Await any remaining subscriptions
        if (tasks.Count > 0)
        {
            await Task.WhenAll(tasks);
        }
    }
    
    private static async Task<BitCraft.Spacetime.SubscriptionHandle> Subscribe(DbConnection conn, string[] subscriptions)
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

    private static void RegisterHandlers(DbConnection connection)
    {
        LocationState.RegisterHandlers(connection);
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