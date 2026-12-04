using BitCraft.Spacetime;
using SpacetimeDB;

namespace BotClient.SignIn;

public class SignInManager(SpacetimeDBNetworkManager spacetimeDbNetworkManager, AppSettings settings)
{
    private readonly ApiServerManager _apiServerManager = new();

    #region Private Methods

    private void OnDisconnect(IDbConnection dbConnection, Exception exception)
    {
        if (exception != null)
        {
            Logger.Error($"OnDisconnect: {exception}");
        }

        spacetimeDbNetworkManager.RemoveConnection(dbConnection);
    }

    private static void ProcessReducerHandler(DbConnection regionConnection, ulong entityId, ReducerEventContext eventContext, TaskCompletionSource<bool> taskCompletionSource) => eventContext.HandleReducer(
        regionConnection,
        entityId,
        () => taskCompletionSource.SetResult(true),
        () => taskCompletionSource.SetResult(false));

    private async Task<(BitCraft.Global.DbConnection, string)> ConnectGlobal(string uri, string name, string authToken)
    {
        var taskCompletionSource = new TaskCompletionSource<bool>();
        string token = null;

        var dbConnection = BitCraft.Global.DbConnection.Builder()
            .WithUri(uri)
            .WithDatabaseName(name)
            .WithToken(authToken)
            .OnConnect((_, _, receivedToken) =>
            {
                token = receivedToken;
                taskCompletionSource.SetResult(true);
            })
            .OnConnectError(exception =>
            {
                Logger.Error($"OnConnectError: {exception}");
                taskCompletionSource.SetResult(false);
            })
            .OnDisconnect(OnDisconnect)
            .Build();

        spacetimeDbNetworkManager.AddConnection(dbConnection);
        if (await taskCompletionSource.Task)
        {
            return (dbConnection, token);
        }

        spacetimeDbNetworkManager.RemoveConnection(dbConnection);
        return (null, null);
    }

    private static async Task<(BitCraft.Global.RegionConnectionInfo regionConnectionInfo, bool isNewPlayer)> FindOrCreatePlayer(BitCraft.Global.DbConnection globalConnection)
    {
        var isNewPlayer = false;
        var userRegionStates = await globalConnection.Db.UserRegionState.RemoteQuery($"WHERE identity = {globalConnection.Identity!.Value.ToQueryString()}");
        var userRegionState = userRegionStates.FirstOrDefault();
        if (userRegionState == null)
        {
            var subscriptionHandle = await SubscribeToUserRegionState(globalConnection);
            isNewPlayer = true;
            userRegionState = await CreatePlayer(globalConnection);
            subscriptionHandle.Unsubscribe();
        }

        var regionConnectionInfos = await globalConnection.Db.RegionConnectionInfo.RemoteQuery($"WHERE id = {userRegionState.RegionId}");
        return (regionConnectionInfos.FirstOrDefault(), isNewPlayer);
    }

    private static async Task<BitCraft.Global.SubscriptionHandle> SubscribeToUserRegionState(BitCraft.Global.DbConnection globalConnection)
    {
        var taskCompletionSource = new TaskCompletionSource<bool>();

        var subscriptionHandle = globalConnection.SubscriptionBuilder()
            .OnApplied(_ => taskCompletionSource.SetResult(true))
            .OnError((_, exception) =>
            {
                Logger.Error($"Subscription error during {nameof(SubscribeToUserRegionState)}: {exception}");
                taskCompletionSource.SetResult(false);
            })
            .Subscribe(new[] { "SELECT * FROM user_region_state" });

        var success = await taskCompletionSource.Task;
        return success ? subscriptionHandle : null;
    }

    private static async Task<BitCraft.Global.UserRegionState> CreatePlayer(BitCraft.Global.DbConnection globalConnection)
    {
        var taskCompletionSource = new TaskCompletionSource<BitCraft.Global.UserRegionState>();

        globalConnection.Reducers.PlayerCreate();
        globalConnection.Db.UserRegionState.OnInsert += UserRegionState_OnInsert;

        var result = await taskCompletionSource.Task;
        globalConnection.Db.UserRegionState.OnInsert -= UserRegionState_OnInsert;

        return result;

        void UserRegionState_OnInsert(BitCraft.Global.EventContext context, BitCraft.Global.UserRegionState row)
        {
            if (row.Identity == globalConnection.Identity!.Value)
            {
                taskCompletionSource.SetResult(row);
            }
        }
    }

    private async Task<DbConnection> ConnectRegion(string uri, string name, string authToken)
    {
        var taskCompletionSource = new TaskCompletionSource<bool>();

        var dbConnection = DbConnection.Builder()
            .WithUri(uri)
            .WithDatabaseName(name)
            .WithToken(authToken)
            .OnConnect((_, _, _) => taskCompletionSource.SetResult(true))
            .OnConnectError(exception =>
            {
                Logger.Error($"OnConnectError: {exception}");
                taskCompletionSource.SetResult(false);
            })
            .OnDisconnect(OnDisconnect)
            .Build();

        spacetimeDbNetworkManager.AddConnection(dbConnection);
        if (await taskCompletionSource.Task)
        {
            return dbConnection;
        }

        spacetimeDbNetworkManager.RemoveConnection(dbConnection);
        return null;
    }

    private static async Task<SubscriptionHandle> SubscribeToUserState(DbConnection regionConnection)
    {
        var taskCompletionSource = new TaskCompletionSource<bool>();

        var subscriptionHandle = regionConnection.SubscriptionBuilder()
            .OnApplied(_ => taskCompletionSource.SetResult(true))
            .OnError((_, exception) =>
            {
                Logger.Error($"Subscription error during {nameof(SubscribeToUserState)}: {exception}");
                taskCompletionSource.SetResult(false);
            })
            .Subscribe(new[] { "SELECT * FROM user_state" });

        var success = await taskCompletionSource.Task;
        return success ? subscriptionHandle : null;
    }

    private static async Task<UserState> GetUserState(DbConnection regionConnection)
    {
        var userState = regionConnection.Db.UserState.Identity.Find(regionConnection.Identity!.Value);
        if (userState != null)
        {
            return userState;
        }

        var taskCompletionSource = new TaskCompletionSource<UserState>();

        regionConnection.Db.UserState.OnInsert += UserState_OnInsert;
        var result = await taskCompletionSource.Task;
        regionConnection.Db.UserState.OnInsert -= UserState_OnInsert;

        return result;

        void UserState_OnInsert(EventContext context, UserState row)
        {
            if (row.Identity == regionConnection.Identity.Value)
            {
                taskCompletionSource.SetResult(row);
            }
        }
    }

    private static async Task<bool> JoinQueue(DbConnection regionConnection, UserState userState)
    {
        if (userState.CanSignIn)
        {
            return true;
        }

        var taskCompletionSource = new TaskCompletionSource<bool>();

        regionConnection.Reducers.PlayerQueueJoin();
        regionConnection.Db.UserState.OnUpdate += UserState_OnUpdate;

        var result = await taskCompletionSource.Task;
        regionConnection.Db.UserState.OnUpdate -= UserState_OnUpdate;

        return result;

        void UserState_OnUpdate(EventContext eventContext, UserState oldValue, UserState newValue)
        {
            if (newValue.EntityId == userState.EntityId && newValue.CanSignIn)
            {
                taskCompletionSource.SetResult(true);
            }
        }
    }

    private static async Task<bool> SignIn(DbConnection regionConnection, ulong entityId)
    {
        var taskCompletionSource = new TaskCompletionSource<bool>();

        regionConnection.Reducers.SignIn(new PlayerSignInRequest { OwnerEntityId = entityId });
        regionConnection.Reducers.OnSignIn += Reducers_OnSignIn;

        var result = await taskCompletionSource.Task;
        regionConnection.Reducers.OnSignIn -= Reducers_OnSignIn;

        return result;

        void Reducers_OnSignIn(ReducerEventContext eventContext, PlayerSignInRequest request) => ProcessReducerHandler(regionConnection, entityId, eventContext, taskCompletionSource);
    }

    #endregion

    #region Public Methods

    public async Task<(BitCraft.Global.DbConnection globalConnection, DbConnection regionConnection, ulong entityId, bool isNewPlayer)> SignIn(string email)
    {
        var moduleUri = settings.GlobalModuleUri;
        var moduleName = settings.GlobalModuleName;
        string authToken = null;
        
        if (settings.UseApiServer)
        {
            authToken = await _apiServerManager.Authenticate(email, string.Empty);
            if (string.IsNullOrEmpty(authToken))
            {
                return (null, null, 0, false);
            }

            if (!await _apiServerManager.AuthenticateSteam(email, string.Empty))
            {
                return (null, null, 0, false);
            }

            (moduleUri, moduleName) = await _apiServerManager.GetGlobalModuleConnectionInfo();
            if (string.IsNullOrEmpty(moduleUri) || string.IsNullOrEmpty(moduleName))
            {
                return (null, null, 0, false);
            }
        }

        var (globalConnection, globalConnectionToken) = await ConnectGlobal(moduleUri, moduleName, authToken);
        if (globalConnection == null)
        {
            return (null, null, 0, false);
        }
        
        string identityString = globalConnection.Identity!.Value.ToQueryString();
        globalConnection?.Reducers.SetRoleForIdentity(identityString, BitCraft.Global.Role.Gm);

        var (regionConnectionInfo, isNewPlayer) = await FindOrCreatePlayer(globalConnection);
        if (regionConnectionInfo == null)
        {
            return (null, null, 0, false);
        }

        var regionConnection = await ConnectRegion(regionConnectionInfo.Host, regionConnectionInfo.Module, globalConnectionToken);
        if (regionConnection == null)
        {
            return (null, null, 0, false);
        }

        var subscriptionHandle = await SubscribeToUserState(regionConnection);
        if (subscriptionHandle == null)
        {
            return (null, null, 0, false);
        }

        var userState = await GetUserState(regionConnection);

        if (userState == null ||
            !await JoinQueue(regionConnection, userState) ||
            !await SignIn(regionConnection, userState.EntityId))
        {
            subscriptionHandle.Unsubscribe();
            return (null, null, 0, false);
        }

        subscriptionHandle.Unsubscribe();
        return (globalConnection, regionConnection, userState.EntityId, isNewPlayer);
    }

    #endregion
}