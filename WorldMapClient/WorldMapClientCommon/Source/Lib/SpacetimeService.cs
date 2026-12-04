using BitCraft.Spacetime;
using SpacetimeDB;
using WorldMapClient.Source.Lib.Utils;

public static class SpacetimeService
{
    public static Action<DbConnection, Exception> OnDisconnect;

    public static Action<DbConnection, Identity, string> OnConnect;



    public static Action<Exception> OnConnectError;

    public static BitCraft.Global.DbConnection GlobalConnection;
    public static Dictionary<ushort, DbConnection> Connections = [];
    public static Dictionary<ushort, Identity> Identities = [];

    public static void Connect(ushort regionIndex, string host, string dbName)
    {
        var conn = DbConnection.Builder()
                               .WithUri(host)
                               .WithDatabaseName(dbName)
                               // .WithToken("token")
                               .OnConnect(OnConnectInternal)
                               .OnConnectError(OnConnectErrorInternal)
                               .OnDisconnect(OnDisconnectInternal)
                               .Build();
        Connections.Add(regionIndex, conn);
    }

    static void OnDisconnectInternal(DbConnection conn, Exception e)
    {
        if (e != null) OnDisconnect?.Invoke(conn, e);
    }

    static void OnConnectInternal(DbConnection conn, Identity identity, string authToken)
    {
        Log.Info($"Connected as {identity}");
        OnConnect?.Invoke(conn, identity, authToken);
    }

    static void OnConnectErrorInternal(Exception e)
    {
        OnConnectError?.Invoke(e);
    }

    public static bool TryGetConnection(ushort regionIndex, out DbConnection connection)
    {
        return Connections.TryGetValue(regionIndex, out connection);
    }

    public static void AddConnection(ushort regionId, DbConnection connection)
    {
        Logger.Info($"Adding connection {regionId}");
        Connections[regionId] = connection;
    }
}
