using BitCraft.Spacetime;
using System.Threading.Tasks;
using System;
using Global = BitCraft.Global;

static class SubscriptionTask
{
    public static async Task<SubscriptionHandle> RegionSubscribe(string[] subscriptions)
    {
        var subscribed = false;
        var handle = SpacetimeService.conn.SubscriptionBuilder()
            .OnError(OnSubscriptionError)
            .OnApplied((_context) => subscribed = true)
            .Subscribe(subscriptions);

        while (!subscribed)
        {
            await Task.Delay(25);
        }

        return handle;
    }

    public static async Task<Global.SubscriptionHandle> GlobalSubscribe(string[] subscriptions)
    {
        var subscribed = false;
        var handle = SpacetimeService.global.SubscriptionBuilder()
            .OnError(OnSubscriptionError)
            .OnApplied((_context) => subscribed = true)
            .Subscribe(subscriptions);

        while (!subscribed)
        {
            await Task.Delay(25);
        }

        return handle;
    }

    static void OnSubscriptionError(ErrorContext err, Exception exception)
    {
        Log.Error($"Subscription error => {exception.Message}");
    }

    static void OnSubscriptionError(Global.ErrorContext err, Exception exception)
    {
        Log.Error($"Subscription error => {exception.Message}");
    }
}