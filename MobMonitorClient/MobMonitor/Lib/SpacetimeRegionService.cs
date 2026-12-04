//#define BATCH_REQUESTS

using BitCraft.Spacetime;
using SpacetimeDB;

public static class SpacetimeRegionService
{
    public static DbConnection Conn { get; private set; }

    public static Identity Identity { get; private set; }

    public static Action<DbConnection, Exception> OnDisconnect;

    public static Action<DbConnection, Identity, string> OnConnect;

    public static Action<Exception> OnConnectError;

    public static void Connect(string host, string dbName, string token = null)
    {
        var builder = DbConnection.Builder()
            .WithUri(host)
            .WithDatabaseName(dbName)
            .OnConnect(OnConnectInternal)
            .OnConnectError(OnConnectErrorInternal)
            .OnDisconnect(OnDisconnectInternal)
            .WithConfirmedReads(false);

        if (!string.IsNullOrEmpty(token))
        {
            builder = builder.WithToken(token);
        }

        Conn = builder.Build();
    }

    public static void Disconnect()
    {
        Conn.Disconnect();
    }

    static void OnDisconnectInternal(DbConnection conn, Exception e)
    {
        OnDisconnect?.Invoke(conn, e);
    }

    static void OnConnectInternal(DbConnection conn, Identity identity, string authToken)
    {
        Log.Info($"Connected to region as {identity}");
        OnConnect?.Invoke(conn, identity, authToken);
    }

    static void OnConnectErrorInternal(Exception e)
    {
        OnConnectError?.Invoke(e);
    }



    private static List<EnemySpawnRequest> EnemySpawns = new List<EnemySpawnRequest>();
    private static List<ulong> EnemyDespawns = new List<ulong>();
    private static List<EnemyMoveRequest> EnemyMoves = new List<EnemyMoveRequest>();

    public static void EnemySpawn(EnemySpawnRequest r)
    {
#if BATCH_REQUESTS
        EnemySpawns.Add(r);
#else
        Conn.Reducers.EnemySpawn(r);
#endif
    }

    public static void EnemyDespawn(ulong entityId)
    {
#if BATCH_REQUESTS
        EnemyDespawns.Add(entityId);
#else
        Conn.Reducers.EnemyDespawnFromMobMonitor(entityId);
#endif
    }

    public static void EnemyMove(EnemyMoveRequest r)
    {
#if BATCH_REQUESTS
        EnemyMoves.Add(r);
#else
        Conn.Reducers.EnemyMove(r);
#endif
    }

    public static void SendBatchedReducers()
    {
#if BATCH_REQUESTS
        if (EnemySpawns.Count > 0)
        {
            Conn.Reducers.EnemySpawnBatch(EnemySpawns);
            EnemySpawns.Clear();
        }
        if (EnemyDespawns.Count > 0)
        {
            Conn.Reducers.EnemyDespawnFromMobMonitorBatch(EnemyDespawns);
            EnemyDespawns.Clear();
        }
        if (EnemyMoves.Count > 0)
        {
            Conn.Reducers.EnemyMoveBatch(EnemyMoves);
            EnemyMoves.Clear();
        }
#endif
    }
}
