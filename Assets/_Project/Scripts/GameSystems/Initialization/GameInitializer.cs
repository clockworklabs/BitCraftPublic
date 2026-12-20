using BitCraft.GameSystems.AssetManagement;
using System;
using System.Collections;
using System.Linq;

#if UNITY_EDITOR
using UnityEditor;
#endif

using UnityEngine;
using BitCraft.Spacetime;
using SpacetimeDB;
using BitCraft.Onboarding.New;
using BitCraft.UI.Randy;
using System.Collections.Generic;
using RishUI.MemoryManagement;

#if UNITY_IOS && !UNITY_EDITOR
using NotificationServices = UnityEngine.iOS.NotificationServices;
using NotificationType = UnityEngine.iOS.NotificationType;
using RemoteNotification = UnityEngine.iOS.RemoteNotification;
#endif

namespace BitCraft
{
    public delegate void TokenEvent(string token);
    public delegate void LoadingProgressEvent(float value, string message);

    public class GameInitializer : MonoBehaviour
    {
        public static event TokenEvent onToken;
        public static event LoadingProgressEvent onLoadingProgress;
        public static event Action OnSubscriptionsLoaded;
        public static event Action OnFullyInitialized;
        public static event Action OnWorldPlaced;
        public static event Action OnLoadingScreenEnd;
        public static event Action OnDisconnectToTitleScreen;
        public static event Action OnReconnectPresentationChanged;

        public static System.Threading.Thread MainThread { get; private set; }

        [Serializable]
        private class PreReleaseConfig
        {
            public string release;
            public string status;
        }

        private float _resourceSpawnProgress = 0f;

        [Space]
        [SerializeField]
        private int _seed;
        private int Seed => _seed;

        public static GameInitializer Shared;

        private enum InitState
        {
            Connect,
            AwaitUser,
            Complete
        }

        private InitState State { get; set; } = InitState.Connect;

        private Coroutine AwaitInitCoroutine { get; set; }
        public UserState LoggedInUser { get; private set; }
        public bool IsLoading { get; private set; }
        public bool IsInitializing { get; private set; }
        public static bool IsFirstInit { get; private set; } = true;
        public static bool IsFirstConnect { get; private set; } = true;
        public static ulong LocalEntityId { get; private set; }

        private bool IsNewUser { get; set; }
        private bool canSignIn { get; set; }
        public bool SignInReceived { get; set; }

        private BitCraft.Global.SubscriptionHandle GlobalSubscriptionHandle { get; set; }
        public BitCraft.Global.RegionConnectionInfo RegionConnectionInfo { get; set; }


        public bool IsReconnecting { get; private set; }
        public bool ShowReconnectScreen { get; private set; }
        public bool ShowReconnectWarning => IsReconnecting && ReconnectWarningDelayElapsed && !ShowReconnectScreen;
        private const double ReconnectWarningDelaySeconds = 10;
        private const double ReconnectScreenDelaySeconds = 180;
        private bool ReconnectWarningDelayElapsed;
        private double ReconnectStartedAt;
        private bool RegionSubscriptionsReady;
        private bool GlobalSubscriptionsReady;
        private bool RegionNeedsRecovery;
        private bool GlobalNeedsRecovery;
        private bool SignInRequested;
        private bool RegionSignInComplete;
        private bool GlobalSignInComplete;
        private int RecoveryGeneration;
        private Coroutine RecoveryCoroutine;

        [SerializeField]
        private GameObject _splashScreen;

        public byte PreviousRegionId { get; private set; }

        private void Awake()
        {
            if (Shared == null)
            {
                Shared = this;
            }
            else if (Shared != this)
            {
                Destroy(gameObject);
                return;
            }

            FPSCapController.Init();

            MainThread = System.Threading.Thread.CurrentThread;
            try
            {
                System.Threading.Thread.CurrentThread.Name = "!!! SCRIPT THREAD !!!";
            }
            catch { } //If same assembly runs multiple times without reloading it will throw errors. That's fine

            // TODO: Make a menu entry for this and allow the player to pick this limit
            //#if UNITY_EDITOR || UNITY_STANDALONE
            //            //Application.targetFrameRate = 60;
            //#elif !UNITY_EDITOR && (UNITY_IOS || UNITY_ANDROID)
            //            Application.targetFrameRate = 30;
            //#endif

#if UNITY_EDITOR
            // Remove annoying Unity Assert on boot
            if (Application.isPlaying)
            {
                UnityEditor.SceneVisibilityManager.instance.Show(gameObject, false);
            }

            if (EditorUserPrefs.EnableSteamSDK)
            {
                SteamManager.Init();
            }
#else
            SteamManager.Init();
#endif

            FileManager.Init();
            DontDestroyOnLoad(gameObject);
            StartCoroutine(Init());

            VisibleEntityManager.OnSpawnResources += OnSpawnResources;
        }

        private void OnApplicationQuit()
        {
            SteamManager.Shutdown();

            Log.Info("Application Quit");
        }

        public void Quit()
        {
#if UNITY_EDITOR
            EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void RestartApp()
        {
            // Restart process
#if UNITY_EDITOR
            UnityEditor.EditorApplication.ExitPlaymode();
#elif UNITY_STANDALONE_OSX
            Application.Quit(); //TODO restart game on Mac
#else
            string buildName = System.IO.Path.GetFileName(System.Diagnostics.Process.GetCurrentProcess().ProcessName); //BitCraft or BitCraft-QA or something
            string buildLocation = System.IO.Path.Combine(Application.dataPath, ".."); //Path to folder that contains the executable
            string exePath;
#if UNITY_STANDALONE_OSX
            exePath = Path.Combine(buildLocation, "Contents", "MacOS", buildName);
#elif UNITY_STANDALONE_LINUX
            throw new NotImplementedException(); //Restarting process on linux isn't trivial and I don't feel confident implementing it without being able to test
            //exePath = Path.Combine(buildLocation, buildName + ".exe"); //Path would probably look something like this
#else //Windows
            exePath = System.IO.Path.Combine(buildLocation, buildName + ".exe");
#endif

            Multiplatform.API.StartProcess(exePath);
            Application.Quit();
#endif
        }

        private void InitServerListeners()
        {
            SpacetimeService.OnConnect += (conn, identity, authToken) =>
            {
                Log.Info($"Connected.");
                Log.Info("Identity received: " + identity.ToString());
                State = InitState.AwaitUser;

                DisconnectReporter.NotifyConnected(SpacetimeService.RegionModuleName);

                GeneralTransactionHandler.OnConnect(conn);
                conn.Reducers.OnSignIn += (context, _) =>
                {
                    if (conn != SpacetimeService.conn) return;
                    RegionSignInComplete = context.Event.Status is Status.Committed;
                    if (context.Event.Status is Status.Failed or Status.OutOfEnergy) ShowConnectionErrorTakeover();
                };
                conn.Reducers.OnPlayerQueueJoin += context =>
                {
                    if (IsReconnecting && context.Event.Status is Status.Failed or Status.OutOfEnergy)
                        ShowConnectionErrorTakeover();
                };
                Dimensions.Init();

                ResourceState.RegisterHandlers();
                PavedTileState.RegisterHandlers();
                PillarShapingState.RegisterHandlers();
                FootprintTileState.RegisterHandlers();
                FloatingPlatforms.RegisterHandlers();
                LocationState.RegisterHandlers();
                LootChestState.RegisterHandlers();
                MobileEntityState.RegisterHandlers();
                ClaimTileState.RegisterHandlers();
                KnowledgeLoreState.RegisterHandlers();
                ProjectSiteState.RegisterHandlers();
                PathfindingDesc.SubscribeToDatabase();
                TerrainChunkState.SubscribeToDatabase();

                SpacetimeService.conn.Db.PlayerRegionTransferEvent.OnInsert += PlayerRegionTransferEvent_OnInsert;
                SpacetimeService.conn.Db.PlayerNotificationEvent.OnInsert += PlayerNotificationEvent_OnInsert;

                SpacetimeService.conn.SubscriptionBuilder()
                    .OnApplied(_ => { if (conn == SpacetimeService.conn) RegionSubscriptionsReady = true; })
                    .OnError((_, exception) => { Debug.LogException(exception); ShowConnectionErrorTakeover(); })
                    .Subscribe(new string[]
                    {
                        $"SELECT * FROM user_state WHERE identity={identity.ToQueryString()}",
                        "SELECT * FROM player_queue_state"
                    });
            };

            SpacetimeService.OnConnectError += (error) =>
            {
                DisconnectReporter.ReportConnectError(error);
                ShowConnectionErrorTakeover();
                Log.Error($"Connection error: code: {error.HResult} : msg : {error.Message}");
            };
            SpacetimeService.OnDisconnect += (conn, error) =>
            {
                Log.Info("Region disconnected.");
                DisconnectReporter.ReportDisconnect(SpacetimeService.RegionModuleName, error);

                if (error != null) ShowConnectionErrorTakeover();
                else CancelRecovery();
            };
            SpacetimeService.OnGlobalDisconnect += (conn, error) =>
            {
                Log.Info("Global module disconnected.");
                DisconnectReporter.ReportDisconnect(SpacetimeService.GlobalModule, error);
                if (error != null) ShowConnectionErrorTakeover();
                else CancelRecovery();
            };
            SpacetimeService.OnReconnecting += OnReconnecting;

            PlayerSignInHandler.SignedIn += OnSignIn;
        }

        private void InitGlobalServerListeners()
        {
            SpacetimeService.OnGlobalConnect += (conn, identity, authToken) =>
            {
                DisconnectReporter.NotifyConnected(SpacetimeService.GlobalModule);
                GeneralTransactionHandler.OnConnect(conn);

                conn.Reducers.OnSignIn += (context, _) =>
                {
                    if (conn != SpacetimeService.global) return;
                    GlobalSignInComplete = context.Event.Status is Status.Committed;
                    if (context.Event.Status is Status.Failed or Status.OutOfEnergy) ShowConnectionErrorTakeover();
                };
                GlobalSubscriptionHandle = conn.SubscriptionBuilder()
                    .OnApplied(_ => { if (conn == SpacetimeService.global) GlobalSubscriptionsReady = true; })
                    .OnError((_, exception) => { Debug.LogException(exception); ShowConnectionErrorTakeover(); })
                    .Subscribe(new string[]
                {
                    $"SELECT * FROM user_region_state WHERE identity = {identity.ToQueryString()}",
                    "SELECT * FROM region_connection_info",
                });
            };
        }

        private void ShowConnectionErrorTakeover()
        {
            CancelRecovery();
            StopAllCoroutines();
            SpacetimeService.Disconnect();
            SpacetimeService.GlobalDisconnect();
            using (ManagedContext.New())
            {
                UIState.ShowTakeover(new SimpleTakeover
                {
                    title = "Failed to connect",
                    message = "Failed to establish connection to the game server. The server may be down for maintenance. Please try again later.",
                    submitText = "Ok",
                    critical = true,
                    submitAction = DisconnectToTitleScreen,
                });
            }
        }

        private void OnReconnecting(string module, Exception error, NextReconnect next)
        {
            Log.Info($"{module} reconnect attempt {next.Attempt} in {next.Delay.TotalSeconds:F1}s. Error: {error?.GetType().Name}: {error?.Message ?? "Connection closed without an error."}");
            DisconnectReporter.ReportDisconnect(module, error);
            RecoveryGeneration++;
            if (module == SpacetimeService.RegionModuleName)
            {
                RegionSubscriptionsReady = false;
                RegionSignInComplete = false;
                RegionNeedsRecovery = true;
            }
            else
            {
                GlobalSubscriptionsReady = false;
                GlobalSignInComplete = false;
                GlobalNeedsRecovery = true;
            }
            if (IsReconnecting) return;

            IsReconnecting = true;
            ReconnectStartedAt = Time.realtimeSinceStartupAsDouble;
            RequestManager.Shared.RememberActionsForReconnect();
            if (Player.Local != null)
            {
                RequestManager.Shared.InterruptLocalAction(PlayerActionLayer.Base);
                RequestManager.Shared.InterruptLocalAction(PlayerActionLayer.UpperBody);
                PlayerActionController.Shared.CancelMoveInstant();
                Player.Local._mobileEntityBehavior.ClearMoveCompleteCallback();
                LocalPlayerAction.ResetMovementState();
                Player.Local.StopMove(false, false, false);
            }
            OnReconnectPresentationChanged?.Invoke();
            RecoveryCoroutine = StartCoroutine(AwaitReconnect());
        }

        private void Update()
        {
            if (!IsReconnecting || ShowReconnectScreen) return;

            var elapsed = Time.realtimeSinceStartupAsDouble - ReconnectStartedAt;
            if (!ReconnectWarningDelayElapsed && elapsed >= ReconnectWarningDelaySeconds)
            {
                ReconnectWarningDelayElapsed = true;
                OnReconnectPresentationChanged?.Invoke();
            }
            if (elapsed < ReconnectScreenDelaySeconds) return;

            ShowReconnectScreen = true;
            IsLoading = true;
            onLoadingProgress?.Invoke(0.01f, "Reconnecting");
            OnReconnectPresentationChanged?.Invoke();
        }

        private void ResetReconnectPresentation()
        {
            ShowReconnectScreen = false;
            ReconnectWarningDelayElapsed = false;
            ReconnectStartedAt = 0;
            OnReconnectPresentationChanged?.Invoke();
        }

        private IEnumerator AwaitReconnect()
        {
            while (RegionNeedsRecovery || GlobalNeedsRecovery)
            {
                while ((SpacetimeService.conn != null && !RegionSubscriptionsReady) || !GlobalSubscriptionsReady)
                    yield return null;

                var generation = RecoveryGeneration;
                if (RegionNeedsRecovery && !RegionSignInComplete && LoggedInUser != null)
                {
                    SpacetimeService.conn.Reducers.PlayerQueueJoin();
                    while (generation == RecoveryGeneration &&
                           SpacetimeService.conn.Db.UserState.Identity.Find(SpacetimeService.Identity)?.CanSignIn != true)
                        yield return null;
                    if (generation != RecoveryGeneration) continue;
                }

                // Sign-in is idempotent on the server. Gameplay actions with unknown results are not retried.
                if (SignInRequested)
                {
                    if (RegionNeedsRecovery && !RegionSignInComplete)
                        SpacetimeService.conn.Reducers.SignIn(new PlayerSignInRequest { OwnerEntityId = LocalEntityId });
                    if (GlobalNeedsRecovery && !GlobalSignInComplete)
                        SpacetimeService.global.Reducers.SignIn(new Global.PlayerSignInRequest { OwnerEntityId = LocalEntityId });
                    while (generation == RecoveryGeneration &&
                           ((RegionNeedsRecovery && !RegionSignInComplete) || (GlobalNeedsRecovery && !GlobalSignInComplete)))
                        yield return null;
                    if (generation != RecoveryGeneration) continue;
                }

                if (RegionNeedsRecovery) DisconnectReporter.NotifyConnected(SpacetimeService.RegionModuleName);
                if (GlobalNeedsRecovery) DisconnectReporter.NotifyConnected(SpacetimeService.GlobalModule);
                RegionNeedsRecovery = false;
                GlobalNeedsRecovery = false;
            }
            RecoveryCoroutine = null;
            IsReconnecting = false;
            var showedReconnectScreen = ShowReconnectScreen;
            ResetReconnectPresentation();
            Log.Info("Connection recovery complete.");
            // If still initializing, the init sequence resumes the actions once it completes.
            if (!IsInitializing) RequestManager.Shared.ResumeActionsAfterReconnect();
            if (!showedReconnectScreen) yield break;

            if (!IsInitializing)
            {
                IsLoading = false;
                onLoadingProgress?.Invoke(1f, "Done");
            }
            else
            {
                onLoadingProgress?.Invoke(0.01f, "Loading...");
            }
        }

        private void CancelRecovery()
        {
            if (this != null && RecoveryCoroutine != null) StopCoroutine(RecoveryCoroutine);
            RecoveryCoroutine = null;
            IsReconnecting = false;
            RegionNeedsRecovery = false;
            GlobalNeedsRecovery = false;
            ResetReconnectPresentation();
        }

        void OnSignIn()
        {
            Log.Info($"SignIn Event received");
            SignInReceived = true;
        }

        IEnumerator PreventAccess(string preRelease, string preReleaseStatus)
        {
            yield return null;

            using (ManagedContext.New())
            {
                UIState.ShowTakeover(new SimpleTakeover
                {
                    title = preRelease,
                    message = preReleaseStatus,
                    showCancel = false,
                    submitAction = Application.Quit,
                    submitText = "Quit"
                });
            }
        }

        IEnumerator ShowErrorMessage(string msg)
        {
            //AuthToken = null;
            //if (OnToken != null)
            //{
            //    OnToken.Invoke(AuthToken);
            //}

            yield return new WaitForSeconds(0.1f);

            using (ManagedContext.New())
            {
                UIState.ShowTakeover(new SimpleTakeover { message = msg });
            }
        }

        public void PresentAppUpdateScreen()
        {
            IsLoading = false;
            onLoadingProgress?.Invoke(1, "Done");
            using (ManagedContext.New())
            {
                UIState.ShowTakeover(new SimpleTakeover
                {
                    title = "App Update",
                    message = "A new version of BitCraft is available. Update your app to continue playing!",
                    showCancel = false,
                    submitAction = Application.Quit,
                    submitText = "Quit"
                });
            }
        }

        public void PresentWelcomeScreen()
        {
#if UNITY_WEBGL
            UIController.Shared.ShowWelcomeMessage();
#else
#endif
        }

        private IEnumerator AwaitRegionConnectionInfo()
        {
            while (GlobalSubscriptionHandle == null || !GlobalSubscriptionsReady || IsReconnecting)
            {
                yield return null;
            }

            var userRegionState = SpacetimeService.global.Db.UserRegionState.Identity.Find(SpacetimeService.Identity);
            if (userRegionState == null)
            {
                Debug.Log("Creating new player...");
                SpacetimeService.global.Reducers.PlayerCreate();
            }

            while (userRegionState == null)
            {
                yield return null;
                userRegionState = SpacetimeService.global.Db.UserRegionState.Identity.Find(SpacetimeService.Identity);
            }

            Debug.Log($"Found player on region {userRegionState.RegionId}");
            RegionConnectionInfo = SpacetimeService.global.Db.RegionConnectionInfo.Id.Find(userRegionState.RegionId);
        }

        private IEnumerator AwaitUser()
        {
            LoggedInUser = null;
            LocalEntityId = 0;
            while (LoggedInUser == null)
            {
                yield return null;
                LoggedInUser = SpacetimeService.conn.Db.UserState.Identity.Find(SpacetimeService.Identity);
            }
            LocalEntityId = LoggedInUser.EntityId;

            Log.Info("User received -> OK");
        }

        private IEnumerator AwaitCanSignIn()
        {
            Log.Info("Awaiting CanSignIn...");

            UserState userState = null;
            while (userState == null || !userState.CanSignIn)
            {
                userState = SpacetimeService.conn.Db.UserState.EntityId.Find(LoggedInUser.EntityId);
                yield return null;
            }

            Log.Info($"Can sign in for EntityId {userState.EntityId} -> OK");
        }

        private IEnumerator AwaitAssetLoad()
        {
            var done = false;
            GameAssetManager.LoadAllAssets(status =>
            {
                done = status.Complete;
                onLoadingProgress?.Invoke(0.35f + status.Progress * 0.5f, "Loading data...");
            });
            while (!done)
            {
                yield return new WaitForSeconds(0.1f);
            }
        }

        // Keep the loading screen up until the terrain has rendered from the final camera position
        private IEnumerator AwaitTerrainRendered()
        {
            var timeout = Time.realtimeSinceStartup + 5f;
            while (HexTerrain.Instance != null && !HexTerrain.Instance.IsReadyToRender && Time.realtimeSinceStartup < timeout)
            {
                yield return null;
            }

            // GPUI occlusion culling uses the previous frame's depth
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame();
        }

        private IEnumerator AwaitPlayerSignIn()
        {
            while (!SignInReceived || !GlobalSignInComplete || IsReconnecting)
            {
                yield return null;
            }

            Log.Info("Local player sign in -> OK");
        }

        private IEnumerator Init()
        {
            BitCraft.Config.Load();

            // Give NetworkManager time to init
            yield return new WaitForEndOfFrame();

            if (Device.IsTablet())
            {
                Screen.orientation = ScreenOrientation.LandscapeLeft;
            }
            InitServerListeners();
            InitGlobalServerListeners();
            Audio.Audio.InitPreConnect();
        }

        public void InitGame(string host = null, string module = null)
        {
            Log.Info($"---------- InitGame {BuildVersion.StaticDisplayString}");

            if (AwaitInitCoroutine != null)
            {
                StopCoroutine(AwaitInitCoroutine);
            }

            AwaitInitCoroutine = StartCoroutine(AwaitInitialization(host, module));
        }

        public void InterruptInitCoroutine()
        {
            if (AwaitInitCoroutine != null)
            {
                StopCoroutine(AwaitInitCoroutine);
                AwaitInitCoroutine = null;
            }
        }

        private IEnumerator AwaitInitialization(string host, string module)
        {
            IsLoading = true;
            IsInitializing = true;
            // Lag compensation

            _resourceSpawnProgress = 0f;

            onLoadingProgress?.Invoke(0.01f, "Connecting...");
            if (IsFirstConnect)
            {
                SpacetimeService.GlobalConnect(host, module);

                yield return AwaitRegionConnectionInfo();
                host = RegionConnectionInfo.Host;
                module = RegionConnectionInfo.Module;
            }

            State = InitState.AwaitUser;

            if (IsFirstInit)
            {
                HexMetrics.InitializeHashGrid(Seed);
            }

            SpacetimeService.Connect(host, module);

            while (!RegionSubscriptionsReady || IsReconnecting)
            {
                yield return null;
            }

            Log.Info("Awaiting user...");
            yield return AwaitUser();
            Log.Info("Awaiting user... Done!");

            yield return ServerTime.SyncTime(host, module);

            yield return new WaitUntil(() => RegionSubscriptionsReady && !IsReconnecting);
            Log.Info("Joining queue...");
            RequestManager.Shared.PlayerQueueJoin();

            yield return AwaitCanSignIn();

            MainSceneController.Shared.VisibleEntityManager.EarlyInit();
            if (IsFirstConnect)
            {
                onLoadingProgress?.Invoke(0.20f, "Loading terrain data...");
                MainSceneController.Shared.EarlyInit();
            }

            onLoadingProgress?.Invoke(0.30f, "Initializing player...");
            yield return SubscriptionQueries.InitCoroutine(LoggedInUser.EntityId);
            Log.Info("Subscription Init... Done!");

            onLoadingProgress?.Invoke(0.35f, "Loading game data...");

            ExtractionRecipeDesc.Init();
            ConstructionRecipeDesc.Init();
            CollectibleDesc.Init();
            VaultCollectible.Init();
            DeconstructionRecipeDesc.Init();
            ResourceDesc.Init();
            ResourcePlacementRecipeDesc.Init();
            TerraformRecipeDesc.Init();
            LightCache.Init();
            NearbyFlameFakeBuff.Init();
            BorderRenderer.Instance.Init();

            if (IsFirstInit)
            {
                Audio.Audio.InitPostConnect();
            }

            OnSubscriptionsLoaded?.Invoke();

            yield return AwaitAssetLoad();
            Log.Info("Asset Load... Done!");

            yield return SubscriptionQueries.SubscribeToWorld();
            Log.Info("World Subscription... Done!");

            InitWithFirstChunk();

            MainSceneController.Shared.InitializeHexTerrain();
            if (IsFirstConnect)
            {
                MainSceneController.Shared.MapMeshBuilder.Init();
            }

            Log.Info("Creating Map Data... Done!");

            onLoadingProgress?.Invoke(0.75f, "Initializing world...");

            WorldPathFinder.CacheInterior();

            onLoadingProgress?.Invoke(0.9f, "Loading resources...");

            yield return null; //VEM may not have gotten STDB table events yet
            float lastProgress = _resourceSpawnProgress;
            while (_resourceSpawnProgress < 1f)
            {
                if (lastProgress != _resourceSpawnProgress)
                {
                    lastProgress = _resourceSpawnProgress;
                    onLoadingProgress?.Invoke(0.9f + (_resourceSpawnProgress * .1f), "Loading resources...");
                }
                yield return null;
            }
            Log.Info("Resource Spawning... Done!");
            if (IsFirstInit && UserPrefs.ShowingClaimsBorders)
            {
                BorderRenderer.IncrementAllBordersVisibilityCounter();
            }

            yield return new WaitUntil(() => RegionSubscriptionsReady && GlobalSubscriptionsReady && !IsReconnecting);
            SignInRequested = true;
            RegionSignInComplete = false;
            GlobalSignInComplete = false;
            ulong entityId = SpacetimeService.conn.Db.UserState.Identity.Find(SpacetimeService.Identity).EntityId;
            Log.Info($"Sending Sign In... ({entityId})");
            SpacetimeService.conn.Reducers.SignIn(new PlayerSignInRequest() { OwnerEntityId = LocalEntityId });
            SpacetimeService.global.Reducers.SignIn(new Global.PlayerSignInRequest() { OwnerEntityId = LocalEntityId });

            yield return AwaitPlayerSignIn();
            Log.Info("SignIn... Done!");

            if (!IsFirstConnect)
            {
                onLoadingProgress?.Invoke(0.99f, "Done");
                yield return new WaitForSeconds(0.5f);
            }

            // Render the story intro behind the loading screen so the world never shows between them.
            if (IsFirstInit && IntroCinematicController.Instance.ShowStoryIntroIfPending())
            {
                yield return null;
            }

            Log.Info("Init -> COMPLETE");

            RegisterDevice();

            State = InitState.Complete;

            Audio.Audio.NotifyGameStarted();

            if (IsFirstConnect && IsNewUser)
            {
                PresentWelcomeScreen();
            }

            // Init Target Manager
            TargetManager.Init();

            AwaitInitCoroutine = null;

            if (IsFirstInit)
            {
                QuestChainManager.Instance.Init();
            }

            yield return CompendiumModal.PrepareInteractions();

            if (IsFirstInit)
            {
                yield return StartCoroutine(IntroCinematicController.Instance.Initialize());
            }
            CameraController.Instance.SetActive(true);
            HotkeysActions.BasicControls.MoveOnMap.Disable();

            // Shift the floating origin while the loading screen still covers the world
            OnWorldPlaced?.Invoke();

            yield return AwaitTerrainRendered();

            // Free what the previous session or region left behind (materials, meshes and textures nothing uses)
            // while the loading screen still hides the hitch.
            yield return Resources.UnloadUnusedAssets();
            onLoadingProgress?.Invoke(1f, "Done");

            // After progress 1 so the new tree mounts loaded; rebuilding earlier uncovers the world
            if (!IsFirstConnect)
            {
                ManualUpdater.RegenTree();
            }

            OnLoadingScreenEnd?.Invoke();
            OnFullyInitialized?.Invoke();

            // Pick the craft or extraction back up if an automatic reconnect interrupted it.
            RequestManager.Shared.ResumeActionsAfterReconnect();

            yield return null;

            //destroy after if there are any systems that are a frame behind (e.g. Cinemachine)
            GameObject.Destroy(_splashScreen);

            Log.Info("Initialized");
            IsLoading = false;
            IsInitializing = false;
            IsFirstInit = false;
            IsFirstConnect = false;
        }

        public void DisconnectToTitleScreen()
        {
            CancelRecovery();
            StopAllCoroutines();
            RequestManager.Shared.ForgetActionsForReconnect();
            GlobalSubscriptionsReady = false;
            GlobalSignInComplete = false;
            GlobalSubscriptionHandle = null;
            MainSceneController.Shared.VisibleEntityManager.Reset();
            SpacetimeService.DisconnectAndClearAll();

            ResetStateOnDisconnect();
            StartCoroutine(DisconnectRefreshUIDelayed(0f));
            IsFirstConnect = true;

            onLoadingProgress?.Invoke(0f, "");
            OnDisconnectToTitleScreen?.Invoke();
        }

        private IEnumerator DisconnectRefreshUIDelayed(float loadingProgress, string loadingText = "")
        {
            onLoadingProgress?.Invoke(0f, "");
            //Refreshing UI same frame as disconnect causes a ton of errors
            yield return null;
            ManualUpdater.RegenTree();
            yield return null;
            SpacetimeService.DeallocateConnections();
            onLoadingProgress?.Invoke(loadingProgress, loadingText);
            yield return Resources.UnloadUnusedAssets();
        }

        public void Reconnect(string host, string module)
        {
            RequestManager.Shared.ForgetActionsForReconnect();
            ResetStateOnDisconnect();

            IsInitializing = true;

            Debug.Log("Reconnect");
            onLoadingProgress?.Invoke(0f, "Establishing connection...");
            InitGame(host, module);
        }

        private void ResetStateOnDisconnect()
        {
            SignInRequested = false;
            RegionSignInComplete = false;
            RegionSubscriptionsReady = false;
            Feature.ClearPools();
            CameraController.Instance?.SetActive(false);
            if (AtmosphericManager.Shared != null)
            {
                AtmosphericManager.Shared.enabled = false;
            }
            Audio.Audio.OnDisconnect();
            LocalPlayerAction.BlockMovement = false;

            LoggedInUser = null;
            SignInReceived = false;
        }

        private void InitWithFirstChunk()
        {
            // Init local player first
            var user = SpacetimeService.conn.Db.UserState.Identity.Find(SpacetimeService.Identity);
            var localPlayerState = PlayerState.Get(user.EntityId);

            Instantiate(GameAssetManager.LocalPlayerModel);
            Player.Local.EntityId = localPlayerState.EntityId;
            Player.Local.InitMobileEntity();
            LocalPlayerAction.ClearPath();

            // Init the main scene
            MainSceneController.Shared.Init();
            AtmosphericManager.Shared.Init();
            CameraController.Instance.UpdateSkyboxAndPostProcessing();
            TinyBirdManager.Instance.Init();
            GlobalWorldMapRenderer.Instance.Init();

            // Init the discovery module
            Discovery.Init();

            MainSceneController.Shared.VisibleEntityManager.OnPlayerMoved();
        }

        public void RegisterDevice()
        {
#if UNITY_IOS && !UNITY_EDITOR
                NotificationServices.RegisterForNotifications(
                    NotificationType.Alert |
                    NotificationType.Badge |
                    NotificationType.Sound
                );
                StartCoroutine(AwaitDeviceToken());
#endif
        }

        private IEnumerator AwaitDeviceToken()
        {
            while (true)
            {
#if UNITY_IOS && !UNITY_EDITOR
                    var deviceToken = UnityEngine.iOS.NotificationServices.deviceToken;
                    if (deviceToken != null) {
                        RequestManager.Shared.RegisterDevice(deviceToken);
                        break;
                    } else if (UnityEngine.iOS.NotificationServices.registrationError != null) {
                        Debug.LogError("Unable to register for notifications: " + UnityEngine.iOS.NotificationServices.registrationError);
                        break;
                    }
#endif
                yield return null;
            }
        }

        private void OnDestroy()
        {
            SpacetimeService.OnReconnecting -= OnReconnecting;
            CancelRecovery();
            VisibleEntityManager.OnSpawnResources -= OnSpawnResources;
        }

        void OnSpawnResources(float progress)
        {
            _resourceSpawnProgress = progress;
        }

        public void LoadWorldResources(float minTime)
        {
            StartCoroutine(LoadWorldResourcesCoroutine(minTime));
        }

        private IEnumerator LoadWorldResourcesCoroutine(float minTime)
        {
            IsLoading = true;
            LocalPlayerAction.BlockMovement = true;

            onLoadingProgress?.Invoke(0.0001f, "Loading resources...");

            yield return new WaitUntil(() => !SubscriptionQueries.IsWaitingOnSubscriptionUpdate);

            // Don't reset the _resourceSpawnProgress, as it's possible that teleporting won't require reloading resources or chunks

            minTime = Math.Max(minTime, 0.01f);

            float lastProgress = 0f;
            float progress = 0f;
            float start = Time.realtimeSinceStartup;

            while (progress < 1f)
            {
                // Display whatever is behind : assets load or minimum loading time
                float elapsed = Time.realtimeSinceStartup - start;
                progress = Math.Min(elapsed / minTime, _resourceSpawnProgress);
                if (lastProgress != progress)
                {
                    lastProgress = progress;
                    onLoadingProgress?.Invoke(Math.Min(progress, 0.99f), "Loading resources...");
                }

                if (elapsed < minTime)
                {
                    // We want to keep the same amount of events as resources spawning [10].
                    yield return new WaitForSeconds(minTime / VisibleEntityManager.ResourceSpawnInvokeSteps);
                }
                else
                {
                    // Once past the minimum loading time, finish as soon as possible
                    yield return null;
                }
            }

            Player.Local.OnTeleportEnded();

            yield return AwaitTerrainRendered();
            yield return Resources.UnloadUnusedAssets();
            Log.Info("Teleport loading -> COMPLETE");
            onLoadingProgress?.Invoke(1f, "Loading resources...");

            IsLoading = false;
            OnLoadingScreenEnd?.Invoke();

            // Give a bit of time to see the updated loading bar
            yield return new WaitForSeconds(0.25f);
        }

        private void PlayerRegionTransferEvent_OnInsert(EventContext arg1, PlayerRegionTransferEvent insertedVal)
        {
            var newRegionIndex = insertedVal.NewRegionIndex;
            TransferToRegion(newRegionIndex);
        }

        private void TransferToRegion(byte newRegionIndex)
        {
            var info = SpacetimeService.global.Db.RegionConnectionInfo.Id.Find(newRegionIndex);
            if (info == null)
            {
                throw new Exception($"No connection info for region {newRegionIndex}");
            }

            PreviousRegionId = SpacetimeService.global.Db.RegionConnectionInfo.Iter().Where(i => i.Module == SpacetimeService.RegionModuleName).Select(i => i.Id).FirstOrDefault();

            MainSceneController.Shared.VisibleEntityManager.Reset();
            SpacetimeService.Disconnect();
            SpacetimeService.ClearConnection();
            Reconnect(info.Host, info.Module);
        }

        private void PlayerNotificationEvent_OnInsert(EventContext context, PlayerNotificationEvent row)
        {
            if (row.Message.StartsWith("Player housing needs to be empty to be transferred across regions"))
            {
                using (ManagedContext.New())
                {
                    UIState.ShowTakeover(new SimpleTakeover
                    {
                        title = "Housing Transfer",
                        message = row.Message,
                        submitText = "Ok",
                        showCancel = false
                    });
                }
            }
            else
            {
                UIState.ShowBannerNotification(row.Message, row.Severity);
            }
        }

        public void CancelRegionTransfer()
        {
            if (AwaitInitCoroutine == null || PreviousRegionId == 0)
            {
                return;
            }

            SpacetimeService.conn.Reducers.PlayerCancelRegionTransfer();
            TransferToRegion(PreviousRegionId);
        }
    }
}