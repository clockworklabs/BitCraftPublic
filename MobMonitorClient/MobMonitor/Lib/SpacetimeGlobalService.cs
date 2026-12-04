using BitCraft.Global;
using SpacetimeDB;

public static class SpacetimeGlobalService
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
		Log.Info($"Connected to global module as {identity}");
		OnConnect?.Invoke(conn, identity, authToken);
	}

	static void OnConnectErrorInternal(Exception e)
	{
		OnConnectError?.Invoke(e);
	}
}
