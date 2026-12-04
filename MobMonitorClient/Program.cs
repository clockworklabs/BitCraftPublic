using BitCraft.MobMonitor;
using MobMonitorClient.MobMonitor;
using System.Collections.Concurrent;

// declare a thread safe queue to store commands in format (command, args)
ConcurrentQueue<(string, string)> input_queue = new();

// declare a threadsafe cancel token to cancel the process loop
CancellationTokenSource cancel_token = new();

await Main();

void UpdateSubscriptionsThread()
{
    var updatingDB = true;
    MobMonitorInitializer.OnSubscriptionComplete += () => updatingDB = false;

    while (updatingDB)
    {
        SpacetimeRegionService.Conn?.FrameTick();
        SpacetimeGlobalService.Conn?.FrameTick();
        Thread.Sleep(100);
    }
}

async Task Main()
{
    if (!Arguments.Init())
    {
        return;
    }

    Console.WriteLine("Starting Mob Monitor");

    new Thread(UpdateSubscriptionsThread).Start();

    Console.WriteLine("Initializing");

    var monitor = new MobMonitor();

    await monitor.Init();

    Console.WriteLine("Starting process");

    // Cleaning up unaffiliated enemies
    monitor.RemoveUnaffiliatedMobsOnBoot();
    // loop until cancellation token

    // Sync to second
    Thread.Sleep(1000 - DateTime.Now.Millisecond);
    if (Arguments.Delay > 0)
    {
        Thread.Sleep(Arguments.Delay);
    }

    double[] ms = new double[10];
    var msCounter = 0;
    var sleep = Arguments.Sleep > 0 ? Arguments.Sleep : 100;

    Dimensions.SetCurrentDimension(SpacetimeRegionService.Conn.Db.DimensionDescriptionState.DimensionId.Find(Dimensions.OVERWORLD));
    WorldPathFinder.CacheInterior();

    var nextConfigLoad = DateTime.Now.Add(new TimeSpan(0, 1, 0));

    while (!cancel_token.IsCancellationRequested)
    {
        var start = DateTime.Now;
        SpacetimeRegionService.Conn.FrameTick();
        monitor.Update();
        SpacetimeRegionService.SendBatchedReducers();
        var elapsed = DateTime.Now.Subtract(start);

        if (Arguments.FrameDebug)
        {
            ms[msCounter++] = elapsed.TotalMilliseconds;
            if (msCounter == 10)
            {
                msCounter = 0;
                var avg = ms.Sum() / 10;
                Log.Info($"Average ms = {avg}");
            }
        }

        if (start > nextConfigLoad)
        {
            Config.Load();
            nextConfigLoad = start + new TimeSpan(0, 1, 0);
        }
        Thread.Sleep(Mathf.Max(0, sleep - (int)elapsed.TotalMilliseconds));
    }

    SpacetimeRegionService.Conn.Disconnect();
    SpacetimeGlobalService.Conn.Disconnect();
}

