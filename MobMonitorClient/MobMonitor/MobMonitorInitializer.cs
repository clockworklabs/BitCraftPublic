namespace BitCraft.MobMonitor
{
    using System;
    using System.Threading.Tasks;
    using MobMonitorClient.MobMonitor;
    using Spacetime;
    using SpacetimeDB;

    public static class MobMonitorInitializer
    {
        private static bool IdentityReceived = false;
        private static string server;
        private static string module;

        public static Action OnSubscriptionComplete;

        public static async Task Init()
        {
            // Give NetworkManager time to init
            await Task.Delay(100);

            InitServerListeners();

            await InitMonitor();
        }

        private static void Instance_onDisconnect(DbConnection conn, Exception e)
        {
            Log.Info($"Disconnected. {e?.Message}");
            Environment.Exit(1);
        }

        private static void InitServerListeners()
        {
            SpacetimeRegionService.OnConnect += (conn, identity, token) =>
            {
                Log.Info("Connected.");
                Log.Info("Identity received: " + identity.ToString());
                IdentityReceived = true;

                // DAB Note: eventually, if we want to handle resources or pavement on the mob monitor...
                // ResourceState.RegisterHandlers();
                // PavedTileState.RegisterHandlers();
                FootprintTileState.RegisterHandlers();
                LocationState.RegisterHandlers();
                LightCache.Init();
            };
            SpacetimeRegionService.OnDisconnect += Instance_onDisconnect;

            SpacetimeRegionService.OnConnectError += (e) =>
            {
                Log.Error($"Connection error: code: {e.HResult} : msg : {e.Message}");
                Environment.Exit(1);
            };
        }

        public static async Task InitMonitor()
        {
            Config.Load();
            Log.Info("---------- Initializing Mob Monitor -----------");

            await GetRegionInfoFromGlobalModule();
            await AwaitInitialization();
        }

        private static void OnGlobalModuleDisconnect(Global.DbConnection conn, Exception error)
        {
            Log.Error($"Diconnected from global module: code: {error.HResult} : msg : {error.Message}");
            Environment.Exit(1);
        }

        private static async Task GetRegionInfoFromGlobalModule()
        {
            SpacetimeGlobalService.OnConnect += (conn, identity, token) =>
            {
                Log.Info("Connection to global module was established");
            };
            SpacetimeGlobalService.OnConnectError += (e) =>
            {
                Log.Error($"Connection to global module failed. Error: code: {e.HResult} : msg : {e.Message}");
                Environment.Exit(1);
            };
            SpacetimeGlobalService.OnDisconnect += OnGlobalModuleDisconnect;

            Log.Info($"Connecting with token: {Config.Token?[..5] ?? "no token"}");
            SpacetimeGlobalService.Connect(Arguments.Server, Arguments.GlobalModule, Config.Token);
            while (SpacetimeGlobalService.Conn == null || !SpacetimeGlobalService.Conn.IsActive)
            {
                await Task.Delay(25);
            }
            Log.Info("Connection to global module established. Retreiving region connection info...");

            // retrieve connection info
            var connectionInfo = await SpacetimeGlobalService.Conn.Db.RegionConnectionInfo.RemoteQuery($"WHERE id = {Arguments.RegionId}");
            if (connectionInfo.Length < 1)
            {
                Log.Error($"Failed to retrieve connection info for region id: {Arguments.RegionId}");
                Environment.Exit(1);
            }

            server = connectionInfo[0].Host;
            module = connectionInfo[0].Module;

            // set region host override if available
            if (!string.IsNullOrEmpty(Arguments.OverrideRegionHost))
            {
                server = Arguments.OverrideRegionHost;
            }

            SpacetimeGlobalService.OnDisconnect -= OnGlobalModuleDisconnect;
            SpacetimeGlobalService.Disconnect();
        }

        private static async Task AwaitInitialization()
        {
            Log.Info($"Running Mob Monitor on Host: {server} Module: {module}");
            Log.Info($"Connecting with token: {Config.Token?[..5] ?? "no token"}");

            SpacetimeRegionService.Connect(server, module, Config.Token);

            while (!IdentityReceived)
            {
                await Task.Delay(25);
            }

            Log.Info("Identity Received");

            while (SpacetimeRegionService.Conn == null || !SpacetimeRegionService.Conn.IsActive)
            {
                await Task.Delay(25);
            }

            // Lag compensation
            await ServerTime.SyncLocalClock();

            MobMonitor.RegisterCallbacks();

            Log.Info("Loading Subscriptions");

            Metrics.Init(Arguments.RegionId);

            await MobMonitorSubscriptions.Init();

            OnSubscriptionComplete?.Invoke();

            Log.Info("Subscriptions... Done!");

            MobMonitor.Instance.LateInit();
        }
    }
}

