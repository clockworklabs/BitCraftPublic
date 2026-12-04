using SpacetimeDB;

namespace BotClient;

public class SpacetimeDBNetworkManager
{
    private readonly List<IDbConnection> activeConnections = new();

    public bool AddConnection(IDbConnection conn)
    {
        if (activeConnections.Contains(conn))
        {
            return false;
        }

        activeConnections.Add(conn);
        return true;
    }

    public bool RemoveConnection(IDbConnection conn)
    {
        return activeConnections.Remove(conn);
    }

    private void ForEachConnection(Action<IDbConnection> action)
    {
        // It's common to call disconnect from Update, which will then modify the ActiveConnections collection,
        // therefore we must reverse-iterate the list of connections.
        for (var x = activeConnections.Count - 1; x >= 0; x--)
        {
            action(activeConnections[x]);
        }
    }

    public void Update()
    {
        ForEachConnection(conn =>
        {
            try
            {
                conn.FrameTick();
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                conn.Disconnect();
            }
        });
    }

    public void OnDestroy() => ForEachConnection(conn => conn.Disconnect());
}