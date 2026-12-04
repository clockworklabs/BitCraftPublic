using BitCraft.Spacetime;
using SpacetimeDB;
using WorldMapClient.Source.Lib.Utils;

namespace WorldMapClientCommon.Source.SpacetimeDB;

public static class ExtensionMethods
{
    public static void HandleReducer(this EventContext eventContext, DbConnection dbConnection, ulong entityId, Action onSuccess, Action onError)
    {
        if (eventContext.Event is not Event<Reducer>.Reducer reducer)
        {
            Logger.Error(entityId, $"Event of type {eventContext.GetType().Name} is not a reducer");
            return;
        }
        
        if (reducer.ReducerEvent.CallerIdentity != dbConnection.Identity)
        {
            return;
        }

        switch (reducer.ReducerEvent.Status)
        {
            case Status.Failed(var error):
                Logger.Error(entityId, $"Reducer '{reducer.ReducerEvent.Reducer.GetType().Name}' failed: {error}");
                onError?.Invoke();
                break;
            case Status.OutOfEnergy:
                Logger.Error(entityId, $"Reducer '{reducer.ReducerEvent.Reducer.GetType().Name}' ran out of energy");
                onError?.Invoke();
                break;
            case Status.Committed:
                onSuccess?.Invoke();
                break;
        }
    }
}