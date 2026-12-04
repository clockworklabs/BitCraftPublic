using BitCraft.Spacetime;
using SpacetimeDB;

public static class SpacetimeService
{
    public static DbConnection conn { get; set; }

    public static Identity Identity { get; private set; }

    public static Action<DbConnection, Exception> OnDisconnect;

    public static Action<DbConnection, Identity, string> OnConnect;

    public static Action<Exception> OnConnectError;



    public static void Connect(string host, string dbName)
    {
        conn = DbConnection.Builder()
        .WithUri(host)
        .WithDatabaseName(dbName)
        //.WithCredentials((SpacetimeDBUtils.IdentityFromString(UserPrefs.Identity), UserPrefs.AuthToken))
        .OnConnect(OnConnectInternal)
        .OnConnectError(OnConnectErrorInternal)
        .OnDisconnect(OnDisconnectInternal)
        .Build();
    }



    static void OnDisconnectInternal(DbConnection conn, Exception e)
    {
        OnDisconnect?.Invoke(conn, e);
    }

    static void OnConnectInternal(DbConnection conn, Identity identity, string authToken)
    {
        OnConnect?.Invoke(conn, identity, authToken);
    }

    static void OnConnectErrorInternal(Exception e)
    {
        OnConnectError?.Invoke(e);
    }
}