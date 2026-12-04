using System;
using System.Collections;
using System.Net.Http;
using System.Threading.Tasks;
using System.Transactions;
using UnityEngine;
using Debug = UnityEngine.Debug;

public static class ServerTime
{
    const int MIN_DELAY_BETWEEN_SYNCS_SEC = 60;

    private static long LocalClockOffsetMs = 0;
    public static bool Initialized { get; private set; } = false;
    private static DateTime LastSyncTimestamp;
    private static string LastHost, LastModule;

    // In milliseconds
    public static long CurrentTime
    {
        get
        {
            if (!Initialized)
            {
                Debug.LogError("Server time has not been synched yet");
                return DateTimeOffset.Now.ToUnixTimeMilliseconds();
            }
            return DateTimeOffset.Now.ToUnixTimeMilliseconds() - LocalClockOffsetMs;
        }
    }

    public static long TimestampToCurrentTime(ulong timestamp)
    {
        if (!Initialized)
        {
            Debug.LogError("Server time yet has not been synched yet");
            return (long)timestamp / 1000;
        }
        return ((long)timestamp / 1000) - LocalClockOffsetMs;
    }

    // In milliseconds
    public static long NextTickFromSeconds(int lapse)
    {
        return NextTickFromMilliseconds(lapse * 1000);
    }

    // In milliseconds
    public static long NextTickFromMilliseconds(int lapse)
    {
        return lapse - (CurrentTime % lapse);
    }

    public static void ResyncTime()
    {
        if ((DateTime.Now - LastSyncTimestamp).TotalSeconds < MIN_DELAY_BETWEEN_SYNCS_SEC)
        {
            return;
        }

        LastSyncTimestamp = DateTime.Now;
        _ = PingServer(LastHost, LastModule);
    }

    #region Spacetime Endpoint
    static double LatencyCounterSec;
    static double TimeDiffCounterSec;
    private static readonly HttpClient _httpClient = new HttpClient();

    private static async Task<long> GetTimestampAsync(string host, string module)
    {
        string url = $"{host}/v1/database/{module}/unstable/timestamp";

        try
        {
            HttpResponseMessage response = await _httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode();

            string jsonString = await response.Content.ReadAsStringAsync();
            return long.Parse(jsonString.Split(':')[1][..^1]);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error retrieving timestamp: {ex.Message}");
            throw;
        }
    }

    public static IEnumerator SyncTime(string host, string module)
    {
        LastHost = host;
        LastModule = module;
        _ = PingServer(host, module);
        yield return new WaitUntil(() => Initialized);
    }

    private static async Task PingServer(string host, string module)
    {
        const int SYNC_REQUEST_COUNT = 20;
        LatencyCounterSec = 0;
        TimeDiffCounterSec = 0;
        LastSyncTimestamp = DateTime.Now;
        double[] rtt = new double[SYNC_REQUEST_COUNT];

        try
        {
            for (int i = 0; i < SYNC_REQUEST_COUNT; i++)
            {
                var clientSendTime = Time.realtimeSinceStartup;
                var serverTimestamp = await GetTimestampAsync(host, module);
                rtt[i] = GetTimestampResponseRtt(clientSendTime, serverTimestamp);
            }

            Array.Sort(rtt);
            LocalClockOffsetMs = (long)(rtt[SYNC_REQUEST_COUNT / 2] * 1000d);//Median
            //LocalClockOffsetMs = (long)(TimeDiffCounterSec / SYNC_REQUEST_COUNT * 1000d); //Avg
        }
        catch (Exception e)
        {
            Log.Error($"Failed to Synchronize Clocks with server. Defaulting to no time difference. Error {e.Message}");
            LocalClockOffsetMs = 0;
        }

        Initialized = true;
        Log.Info($"ServerTime initialized. Current time: {CurrentTime}, Offset: {LocalClockOffsetMs} ms");
    }

    private static double GetTimestampResponseRtt(double clientSendTime, long serverTimestamp)
    {
        var time = Time.realtimeSinceStartupAsDouble;
        var rtt = time - clientSendTime;
        var latency = rtt / 2d;
        LatencyCounterSec += latency;
        var diff = (DateTimeOffset.Now.ToUnixTimeMilliseconds() - (serverTimestamp / 1000)) / 1000d - latency;
        TimeDiffCounterSec += diff;
        return diff;
    }
    #endregion
}