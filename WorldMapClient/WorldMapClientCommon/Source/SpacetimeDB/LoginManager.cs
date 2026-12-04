using BitCraft.Spacetime;
using SpacetimeDB;
using WorldMapClient.Source.Lib.Utils;
using Global = BitCraft.Global;

namespace WorldMapClientCommon.Source.SpacetimeDB;

public class LoginManager(string server, string module, SpacetimeDBNetworkManager spacetimeDbNetworkManager)
{
    public async Task<(Global.DbConnection, Identity, string)> ConnectGlobal(string token = "")
    {
        var taskCompletionSource = new TaskCompletionSource<(Identity, string)>();

        var builder = Global.DbConnection.Builder()
                                  .WithUri(server)
                                  .WithDatabaseName(module)
                                  .OnConnect((_, identity1, authToken1) =>
                                  {
                                      Log.Info($"Connected as {identity1}");
                                      taskCompletionSource.SetResult((identity1, authToken1));
                                  })
                                  .OnConnectError(exception =>
                                  {
                                      Logger.Error($"OnConnectError: {exception}");
                                      taskCompletionSource.SetResult(default);
                                      Environment.Exit(1);
                                  })
                                  .OnDisconnect((_, exception) =>
                                  {
                                      Logger.Info($"OnDisconnect: {exception}");
                                      taskCompletionSource.SetResult(default);
                                  });

        if (!string.IsNullOrEmpty(token))
        {
            builder = builder.WithToken(token);
        }

        var dbConnection = builder.Build();
        spacetimeDbNetworkManager.AddConnection(dbConnection);

        var (identity, authToken) = await taskCompletionSource.Task;
        if (!string.IsNullOrEmpty(authToken))
        {
            return new ValueTuple<Global.DbConnection, Identity, string>(dbConnection, identity, authToken);
        }

        spacetimeDbNetworkManager.RemoveConnection(dbConnection);
        return default;
    }

    public async Task<(DbConnection, Identity, string)> Connect(string token = "")
    {
        var taskCompletionSource = new TaskCompletionSource<(Identity, string)>();

        var builder = DbConnection.Builder()
                                  .WithUri(server)
                                  .WithDatabaseName(module)
                                  .OnConnect((_, identity1, authToken1) =>
                                      taskCompletionSource.SetResult((identity1, authToken1)))
                                  .OnConnectError(exception =>
                                  {
                                      Logger.Error($"OnConnectError: {exception}");
                                      taskCompletionSource.SetResult(default);
                                      Environment.Exit(1);
                                  })
                                  .OnDisconnect((_, exception) =>
                                  {
                                      Logger.Info($"OnDisconnect: {exception}");
                                      taskCompletionSource.SetResult(default);
                                  });

        if (!string.IsNullOrEmpty(token))
        {
            builder = builder.WithToken(token);
        }

        var dbConnection = builder.Build();
        spacetimeDbNetworkManager.AddConnection(dbConnection);

        var (identity, authToken) = await taskCompletionSource.Task;
        if (!string.IsNullOrEmpty(authToken))
        {
            return new ValueTuple<DbConnection, Identity, string>(dbConnection, identity, authToken);
        }

        spacetimeDbNetworkManager.RemoveConnection(dbConnection);
        return default;
    }
}
