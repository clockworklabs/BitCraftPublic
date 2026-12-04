using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BitCraft.Spacetime;
using UnityEditor;
using UnityEngine;

namespace BitCraft
{
    public static class T_WorldControllerConnection
    {
        public static bool IsConnected { get; private set; }
        public static T_SpacetimeDBNetworkManager SpacetimeDbNetworkManager;
        public static Global.DbConnection GlobalConnection { get; private set; }
        public static string AuthToken { get; private set; }

        /// <summary>Current scene (tool/view). Null when disconnected or after ExitScene.</summary>
        public static T_WorldControllerScene CurrentScene { get; private set; }

        /// <summary>Fired when CurrentScene changes (after EnterScene or ExitScene/Disconnect). Argument is the new scene, or null when exiting.</summary>
        public static event Action<T_WorldControllerScene> OnSceneChanged;

        private static CancellationTokenSource _shutdownCts;

        public static void Init()
        {
            if (IsConnected && CurrentScene == T_WorldControllerScene.WorldController) return;

            SpacetimeDbNetworkManager = new T_SpacetimeDBNetworkManager();
            _shutdownCts?.Cancel();
            _shutdownCts = new CancellationTokenSource();

            // Stop background tasks when app/editor is quitting
            Application.quitting += OnAppQuitting;
#if UNITY_EDITOR
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
#endif

            Config.Load();
            _ = EnterSceneAsync(T_WorldControllerScene.WorldController, _shutdownCts.Token);
        }

        public static void RunUpdate()
        {
            SpacetimeDbNetworkManager?.Update();
        }

        public static void Disconnect()
        {
            try
            {
                _shutdownCts?.Cancel();
                SpacetimeDbNetworkManager?.DisconnectAll();
            }
            catch { /* ignore */ }
            finally
            {
                IsConnected = false;
                _heavyTablesSubscribed = false;
                GlobalConnection = null;
                AuthToken = null;
                CurrentScene = null;
                OnSceneChanged?.Invoke(null);
            }
        }

        /// <summary>Leave current scene and remove subscriptions. Disconnects all.</summary>
        public static void ExitScene()
        {
            Disconnect();
        }

        private const int BlockingConnectTimeoutMs = 30_000;
        private const int BlockingSubscribeTimeoutMs = 30_000;

        /// <summary>
        /// Synchronous connect + subscribe to just the global module (no regions).
        /// Use for lightweight operations like FormNpcEmpire that don't need region data.
        /// Callers should wrap in try/finally with Disconnect() in the finally block.
        /// </summary>
        public static void ConnectGlobalBlocking(string host, string modulePrefix, string authToken = null)
        {
            Disconnect();

            SpacetimeDbNetworkManager = new T_SpacetimeDBNetworkManager();
            Config.Load();

            if (string.IsNullOrEmpty(authToken) && !string.IsNullOrEmpty(UserPrefs.AuthToken))
                authToken = UserPrefs.AuthToken;

            if (string.IsNullOrEmpty(authToken))
                throw new Exception("[ConnectGlobalBlocking] No auth token available. Log in via the SpacetimeDB window first.");

            var globalModule = $"{modulePrefix}-global";
            Debug.Log($"[ConnectGlobalBlocking] Connecting to global ({globalModule})...");
            var globalLoginManager = new LoginManager(host, globalModule, SpacetimeDbNetworkManager);

            bool? globalConnected = null;
            Global.DbConnection globalConn = null;
            string resolvedToken = null;

            var globalBuilder = Global.DbConnection.Builder()
                .WithUri(host)
                .WithDatabaseName(globalModule)
                .OnConnect((conn, identity, tok) =>
                {
                    globalConn = conn;
                    resolvedToken = tok;
                    globalConnected = true;
                })
                .OnConnectError(ex =>
                {
                    Debug.LogError($"[ConnectGlobalBlocking] Global connect error: {ex}");
                    globalConnected = false;
                })
                .OnDisconnect((conn, ex) =>
                {
                    if (globalConnected == null)
                        globalConnected = false;
                });

            if (!string.IsNullOrEmpty(authToken))
                globalBuilder = globalBuilder.WithToken(authToken);

            var builtGlobal = globalBuilder.Build();
            globalLoginManager.Connection = builtGlobal;
            SpacetimeDbNetworkManager.AddConnection(0, globalLoginManager);

            var sw = System.Diagnostics.Stopwatch.StartNew();
            while (globalConnected == null)
            {
                if (sw.ElapsedMilliseconds > BlockingConnectTimeoutMs)
                    throw new TimeoutException($"[ConnectGlobalBlocking] Timed out connecting to global ({globalModule}).");
                Thread.Sleep(10);
                builtGlobal.FrameTick();
            }

            if (globalConnected != true || globalConn == null)
                throw new Exception("[ConnectGlobalBlocking] Failed to connect to global module.");

            GlobalConnection = globalConn;
            AuthToken = resolvedToken;

            var globalSubApplied = false;
            globalConn.SubscriptionBuilder()
                .OnApplied(_ => globalSubApplied = true)
                .OnError((_, ex) => Debug.LogError($"[ConnectGlobalBlocking] Global sub error: {ex}"))
                .Subscribe(T_WorldControllerScene.WorldController.GlobalSubscriptionSet.ToArray());

            sw.Restart();
            while (!globalSubApplied)
            {
                if (sw.ElapsedMilliseconds > BlockingSubscribeTimeoutMs)
                    throw new TimeoutException("[ConnectGlobalBlocking] Timed out waiting for global subscription.");
                Thread.Sleep(10);
                builtGlobal.FrameTick();
            }

            IsConnected = true;
            Debug.Log("[ConnectGlobalBlocking] Global connected and subscribed.");
        }

        /// <summary>
        /// Synchronous connect + subscribe for editor tooling (ServerSetupWindow).
        /// Blocks the calling thread until global + all regions are connected and subscriptions applied.
        /// Callers should wrap in try/finally with Disconnect() in the finally block.
        /// </summary>
        public static void InitBlocking(string host, string modulePrefix, int regionCount, string authToken = null)
        {
            // Always clean up stale connections first
            Disconnect();

            SpacetimeDbNetworkManager = new T_SpacetimeDBNetworkManager();
            Config.Load();

            // Resolve auth token from UserPrefs if caller didn't supply one
            if (string.IsNullOrEmpty(authToken) && !string.IsNullOrEmpty(UserPrefs.AuthToken))
                authToken = UserPrefs.AuthToken;

            if (string.IsNullOrEmpty(authToken))
                throw new Exception("[InitBlocking] No auth token available. Log in via the SpacetimeDB window first.");

            Debug.Log($"[InitBlocking] host={host}, modulePrefix={modulePrefix}, regionCount={regionCount}, hasToken=true");

            // --- 1. Connect global, subscribe, spin-wait ---
            var globalModule = $"{modulePrefix}-global";
            Debug.Log($"[InitBlocking] Connecting to global ({globalModule})...");
            var globalLoginManager = new LoginManager(host, globalModule, SpacetimeDbNetworkManager);

            bool? globalConnected = null;
            Global.DbConnection globalConn = null;
            string resolvedToken = null;

            var globalBuilder = Global.DbConnection.Builder()
                .WithUri(host)
                .WithDatabaseName(globalModule)
                .OnConnect((conn, identity, tok) =>
                {
                    Debug.Log($"[InitBlocking] Global OnConnect fired (identity={identity})");
                    globalConn = conn;
                    resolvedToken = tok;
                    globalConnected = true;
                })
                .OnConnectError(ex =>
                {
                    Debug.LogError($"[InitBlocking] Global connect error: {ex}");
                    globalConnected = false;
                })
                .OnDisconnect((conn, ex) =>
                {
                    Debug.LogWarning($"[InitBlocking] Global OnDisconnect fired (ex={ex})");
                    if (globalConnected == null)
                        globalConnected = false;
                });

            if (!string.IsNullOrEmpty(authToken))
                globalBuilder = globalBuilder.WithToken(authToken);

            var builtGlobal = globalBuilder.Build();
            globalLoginManager.Connection = builtGlobal;
            SpacetimeDbNetworkManager.AddConnection(0, globalLoginManager);

            var sw = System.Diagnostics.Stopwatch.StartNew();
            while (globalConnected == null)
            {
                if (sw.ElapsedMilliseconds > BlockingConnectTimeoutMs)
                    throw new TimeoutException($"[InitBlocking] Timed out after {BlockingConnectTimeoutMs}ms connecting to global ({globalModule}). Is the server running at {host}?");

                Thread.Sleep(10);
                builtGlobal.FrameTick();
            }

            if (globalConnected != true || globalConn == null)
                throw new Exception("[InitBlocking] Failed to connect to global module");

            GlobalConnection = globalConn;
            AuthToken = resolvedToken;
            Debug.Log("[InitBlocking] Global connected.");

            // Subscribe global
            var globalSubApplied = false;
            globalConn.SubscriptionBuilder()
                .OnApplied(_ => globalSubApplied = true)
                .OnError((_, ex) => Debug.LogError($"[InitBlocking] Global sub error: {ex}"))
                .Subscribe(T_WorldControllerScene.WorldController.GlobalSubscriptionSet.ToArray());

            sw.Restart();
            while (!globalSubApplied)
            {
                if (sw.ElapsedMilliseconds > BlockingSubscribeTimeoutMs)
                    throw new TimeoutException($"[InitBlocking] Timed out after {BlockingSubscribeTimeoutMs}ms waiting for global subscription.");

                Thread.Sleep(10);
                builtGlobal.FrameTick();
            }
            Debug.Log("[InitBlocking] Global subscribed.");

            // --- 2. Connect each region, subscribe, spin-wait ---
            for (int i = 1; i <= regionCount; i++)
            {
                var regionModule = $"{modulePrefix}-{i}";
                Debug.Log($"[InitBlocking] Connecting to region {i} ({regionModule})...");

                var regionLoginManager = new LoginManager(host, regionModule, SpacetimeDbNetworkManager);
                bool? regionConnected = null;
                BitCraft.Spacetime.DbConnection regionConn = null;

                var regionBuilder = BitCraft.Spacetime.DbConnection.Builder()
                    .WithUri(host)
                    .WithDatabaseName(regionModule)
                    .OnConnect((conn, identity, tok) =>
                    {
                        Debug.Log($"[InitBlocking] Region {i} OnConnect fired");
                        regionConn = conn;
                        regionConnected = true;
                    })
                    .OnConnectError(ex =>
                    {
                        Debug.LogError($"[InitBlocking] Region {i} connect error: {ex}");
                        regionConnected = false;
                    })
                    .OnDisconnect((conn, ex) =>
                    {
                        Debug.LogWarning($"[InitBlocking] Region {i} OnDisconnect (ex={ex})");
                        if (regionConnected == null)
                            regionConnected = false;
                    });

                if (!string.IsNullOrEmpty(resolvedToken))
                    regionBuilder = regionBuilder.WithToken(resolvedToken);

                var builtRegion = regionBuilder.Build();
                regionLoginManager.Connection = builtRegion;
                SpacetimeDbNetworkManager.AddConnection(i, regionLoginManager);

                sw.Restart();
                while (regionConnected == null)
                {
                    if (sw.ElapsedMilliseconds > BlockingConnectTimeoutMs)
                        throw new TimeoutException($"[InitBlocking] Timed out after {BlockingConnectTimeoutMs}ms connecting to region {i} ({regionModule}).");

                    Thread.Sleep(10);
                    builtRegion.FrameTick();
                }

                if (regionConnected != true || regionConn == null)
                    throw new Exception($"[InitBlocking] Failed to connect to region {i}");

                // Subscribe region
                var regionSubApplied = false;
                regionConn.SubscriptionBuilder()
                    .OnApplied(_ => regionSubApplied = true)
                    .OnError((_, ex) => Debug.LogError($"[InitBlocking] Region {i} sub error: {ex}"))
                    .Subscribe(T_WorldControllerScene.WorldController.RegionSubscriptionSet.ToArray());

                sw.Restart();
                while (!regionSubApplied)
                {
                    if (sw.ElapsedMilliseconds > BlockingSubscribeTimeoutMs)
                        throw new TimeoutException($"[InitBlocking] Timed out after {BlockingSubscribeTimeoutMs}ms waiting for region {i} subscription.");

                    Thread.Sleep(10);
                    builtRegion.FrameTick();
                }
                Debug.Log($"[InitBlocking] Region {i} subscribed.");
            }

            IsConnected = true;
            Debug.Log($"[InitBlocking] All connections ready ({regionCount} region(s)).");
        }

        private static void OnAppQuitting()
        {
            Disconnect();
            CleanupQuitHandlers();
        }

#if UNITY_EDITOR
        private static void OnPlayModeStateChanged(PlayModeStateChange s)
        {
            if (s == PlayModeStateChange.ExitingPlayMode)
            {
                Disconnect();
                CleanupQuitHandlers();
            }
        }
#endif

        private static void CleanupQuitHandlers()
        {
            Application.quitting -= OnAppQuitting;
#if UNITY_EDITOR
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
#endif
        }

        /// <summary>Enter a scene: connect and subscribe that scene's global and (if non-empty) region sets. Sets CurrentScene and raises OnSceneChanged. Uses server, module, token from T_WorldController.Instance.</summary>
        public static async Task EnterSceneAsync(T_WorldControllerScene scene, CancellationToken ct = default)
        {
            var wc = T_WorldController.Instance;
            if (wc == null)
            {
                Debug.LogError("[WorldController] T_WorldController not found. Cannot enter scene.");
                return;
            }

            var authToken = string.IsNullOrEmpty(wc.AuthToken) ? UserPrefs.AuthToken : wc.AuthToken;
            if (string.IsNullOrEmpty(authToken))
            {
                Debug.LogError("[WorldController] No auth token. Log in via the SpacetimeDB window first.");
                return;
            }

            T_LoadingPanel.Instance?.Show();
            try
            {
                Disconnect();

                SpacetimeDbNetworkManager = new T_SpacetimeDBNetworkManager();
                _shutdownCts?.Cancel();
                _shutdownCts = new CancellationTokenSource();
                Application.quitting += OnAppQuitting;
#if UNITY_EDITOR
                EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
#endif
                Config.Load();

                await ConnectToGlobalWithSets(wc.GlobalServer, wc.GlobalHost, authToken, scene.GlobalSubscriptionSet, scene.RegionSubscriptionSet, ct);
                if (ct.IsCancellationRequested || !IsConnected) return;

                CurrentScene = scene;
                OnSceneChanged?.Invoke(scene);
            }
            finally
            {
                T_LoadingPanel.Instance?.Hide();
            }
        }

        /// <summary>Connect to global and optionally regions, subscribing the given sets. Sets IsConnected when done.</summary>
        private static async Task ConnectToGlobalWithSets(
            string globalServer, string globalModule, string authTokenIn,
            IReadOnlyList<string> globalSubs, IReadOnlyList<string> regionSubs,
            CancellationToken ct)
        {
            var globalLoginManager = new LoginManager(globalServer, globalModule, SpacetimeDbNetworkManager);
            var (globalConnection, identity, authToken) = await globalLoginManager.ConnectGlobal(authTokenIn);

            if (ct.IsCancellationRequested) return;
            if (globalConnection == null)
            {
                Debug.LogError("Global connection is null after ConnectGlobal(). Check server/module/token.");
                return;
            }

            GlobalConnection = globalConnection;
            AuthToken = authToken;

            var subscribed = false;
            var globalQueries = globalSubs?.ToArray() ?? System.Array.Empty<string>();
            globalConnection.SubscriptionBuilder()
                .OnApplied(_ => subscribed = true)
                .OnError((_, ex) => Debug.LogError($"[Global] Failed to subscribe: {ex}"))
                .Subscribe(globalQueries);

            while (!subscribed)
            {
                if (ct.IsCancellationRequested) return;
                try { await Task.Delay(25, ct); }
                catch (TaskCanceledException) { return; }
            }

            Debug.Log("Global connection subscribed!");

            // Set TotalChunks and init map before any code accesses ExplorationChunksState.TotalChunks
            var worldRegion = globalConnection.Db.WorldRegionState.Iter().FirstOrDefault();
            if (worldRegion != null)
                ExplorationChunksStateV2.SetTotalChunks(worldRegion.RegionWidthChunks * worldRegion.RegionHeightChunks * worldRegion.RegionCount);
            if (GlobalWorldMapRenderer.Instance != null)
                GlobalWorldMapRenderer.Instance.Init();
            GlobalWorldMapDownloader.Init();

            bool hasRegionSubs = regionSubs != null && regionSubs.Count > 0;
            if (!hasRegionSubs)
            {
                HexMetrics.InitializeHashGrid(1234);
                IsConnected = true;
                return;
            }

            var regionCount = globalConnection.Db.RegionConnectionInfo.Count;
            if (regionCount == 0)
            {
                Debug.LogWarning("No regions reported by global. Proceeding without region logins.");
                HexMetrics.InitializeHashGrid(1234);
                IsConnected = true;
                return;
            }

            var connectedCount = 0;
            var regionQueries = regionSubs.ToArray();
            foreach (var info in globalConnection.Db.RegionConnectionInfo.Iter())
            {
                if (ct.IsCancellationRequested) return;
                Debug.Log($"Region connection info {info.Id} - {info.Host} - {info.Module}");
                await LoginToRegion(info.Id, info.Host, info.Module, authToken, regionQueries, ct, () =>
                {
                    Debug.Log($"Connected to region {info.Id}");
                    Interlocked.Increment(ref connectedCount);
                });
            }

            while (!ct.IsCancellationRequested && connectedCount < regionCount)
            {
                try { await Task.Delay(25, ct); }
                catch (TaskCanceledException) { return; }
            }

            if (!ct.IsCancellationRequested)
                FinishConnection();
        }

        private static void FinishConnection()
        {
            Debug.Log("Connected!");
            HexMetrics.InitializeHashGrid(1234);

            // TotalChunks already set from global WorldRegionState before region connections

            IsConnected = true;
        }

        // === On-demand heavy table subscriptions ===
        private static bool _heavyTablesSubscribed;

        /// <summary>
        /// Subscribe to building_state and location_state for all connected regions.
        /// These tables are large and only needed by specific tools (e.g., DetectExistingBuildings).
        /// Safe to call multiple times; subscribes only once.
        /// </summary>
        public static async Task EnsureHeavyTablesSubscribed()
        {
            if (_heavyTablesSubscribed) return;
            if (SpacetimeDbNetworkManager?.RegionConnections == null) return;

            var heavySubs = new[]
            {
                "SELECT * FROM building_state",
                "SELECT * FROM location_state",
            };

            Debug.Log("[WorldController] Subscribing to heavy tables (building_state, location_state) on-demand...");

            var pendingCount = 0;
            var completedCount = 0;

            foreach (var regionConn in SpacetimeDbNetworkManager.RegionConnections)
            {
                var conn = regionConn.Value.Connection as DbConnection;
                if (conn == null) continue;

                pendingCount++;
                conn.SubscriptionBuilder()
                    .OnApplied(_ => Interlocked.Increment(ref completedCount))
                    .OnError((_, ex) => Debug.LogError($"[WorldController] Heavy table sub failed for region {regionConn.Key}: {ex}"))
                    .Subscribe(heavySubs);
            }

            while (completedCount < pendingCount)
            {
                await Task.Delay(25);
            }

            _heavyTablesSubscribed = true;
            Debug.Log($"[WorldController] Heavy tables subscribed for {pendingCount} regions.");
        }

        private static async Task LoginToRegion(
            ushort regionId, string server, string module, string authTokenIn, string[] regionSubs, CancellationToken ct, Action callback)
        {
            try
            {
                var loginManager = new LoginManager(server, module, SpacetimeDbNetworkManager);

                var (newConnection, identity, authToken) = await loginManager.Connect(regionId, authTokenIn);

                if (ct.IsCancellationRequested) return;

                var subscribed = false;
                newConnection?.SubscriptionBuilder()
                    .OnApplied(_ => subscribed = true)
                    .OnError((_, __) => Debug.LogError("Failed to subscribe"))
                    .Subscribe(regionSubs ?? System.Array.Empty<string>());

                while (!subscribed)
                {
                    if (ct.IsCancellationRequested) return;
                    try { await Task.Delay(25, ct); }
                    catch (TaskCanceledException) { return; }
                }

                if (!ct.IsCancellationRequested)
                    callback?.Invoke();
            }
            catch (OperationCanceledException)
            {
                // swallow on quit
            }
            catch (Exception e)
            {
                Debug.LogError($"Error on login {e}");
            }
        }
    }
}