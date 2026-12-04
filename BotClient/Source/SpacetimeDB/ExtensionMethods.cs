using BitCraft.Spacetime;
using SpacetimeDB;

namespace BotClient;

public static class ExtensionMethods
{
    public static void HandleReducer(this ReducerEventContext eventContext, DbConnection regionConnection, ulong entityId, Action onSuccess, Action onError)
    {
        if (eventContext.Identity != regionConnection.Identity)
        {
            return;
        }

        switch (eventContext.Event.Status)
        {
            case Status.Failed(var error):
                Logger.Error(entityId, $"Reducer '{eventContext.Event.Reducer.GetType().Name}' failed: {error}");
                onError?.Invoke();
                break;
            case Status.OutOfEnergy:
                Logger.Error(entityId, $"Reducer '{eventContext.Event.Reducer.GetType().Name}' ran out of energy");
                onError?.Invoke();
                break;
            case Status.Committed:
                onSuccess?.Invoke();
                break;
        }
    }
    
    public static void HandleReducer(this BitCraft.Global.ReducerEventContext eventContext, BitCraft.Global.DbConnection globalConnection, ulong entityId, Action onSuccess, Action onError)
    {
        if (eventContext.Identity != globalConnection.Identity)
        {
            return;
        }

        switch (eventContext.Event.Status)
        {
            case Status.Failed(var error):
                Logger.Error(entityId, $"Reducer '{eventContext.Event.Reducer.GetType().Name}' failed: {error}");
                onError?.Invoke();
                break;
            case Status.OutOfEnergy:
                Logger.Error(entityId, $"Reducer '{eventContext.Event.Reducer.GetType().Name}' ran out of energy");
                onError?.Invoke();
                break;
            case Status.Committed:
                onSuccess?.Invoke();
                break;
        }
    }
    
    public static string ToQueryString(this Identity identity)
    {
        var identityString = identity.ToString().ToLower();

        if (identityString.StartsWith('x'))
        {
            return "0" + identityString;
        }

        if (!identityString.StartsWith("0x"))
        {
            return "0x" + identityString;
        }

        return identityString;
    }
}