using BitCraft.Global;
using SpacetimeDB;

namespace ApiServer;

public static class ReducerEventContextExtensions
{
    public static bool IsSuccessful(this ReducerEventContext eventContext, ILogger logger)
    {
        switch (eventContext.Event.Status)
        {
            case Status.Failed(var error):
                logger.LogError("Reducer '{ReducerName}' failed: {ReducerError}", eventContext.Event.Reducer.GetType().Name, error);
                return false;
            case Status.OutOfEnergy:
                logger.LogError("Reducer '{ReducerName}' ran out of energy", eventContext.Event.Reducer.GetType().Name);
                return false;
            default:
                return true;
        }
    }
}