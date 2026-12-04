using System;
using System.Diagnostics;
using System.Net;
using System.Threading;
using System.Net.Sockets;
using System.Threading.Tasks;

public static class ServerTime
{
    private static int LocalClockOffsetMs = 0;
    public static bool Initialized { get; private set; } = false;

    public static long CurrentTime
    {
        get
        {
            if (!Initialized)
            {
                Log.Error("Server time yet has not been synched yet");
                return DateTimeOffset.Now.ToUnixTimeMilliseconds();
            }
            return DateTimeOffset.Now.ToUnixTimeMilliseconds() + LocalClockOffsetMs;
        }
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


    public static async Task SyncLocalClock()
    {
        if (Initialized)
        {
            return;
        }

        // Compute local clock offset on a separate thread for better accuracy.
        // This is a basic implementation of NTP (https://en.wikipedia.org/wiki/Network_Time_Protocol)
        //new Thread(() => ComputeLocalClockOffset_GameServer()) { IsBackground = true }.Start();
        new Thread(() => ComputeLocalClockOffset_Google()) { IsBackground = true }.Start();

        while (!Initialized)
        {
            await Task.Delay(25);
        }

        Log.Info($"Synched client to server clock. Estimated Local Clock Offset (ms): {LocalClockOffsetMs}");
    }

    public static void ComputeLocalClockOffset_Google()
    {
        try
        {
            //NTP servers seem to limit requests so we can't average a bunch of requests. JIT overhead seems negligible
            Stopwatch timer = new();

            //https://stackoverflow.com/questions/1193955/how-to-query-an-ntp-server-using-c
            // NTP message size - 16 bytes of the digest (RFC 2030)
            var ntpData = new byte[48];
            //Setting the Leap Indicator, Version Number and Mode values
            ntpData[0] = 0x1B; //LI = 0 (no warning), VN = 3 (IPv4 only), Mode = 3 (Client Mode)

            var addresses = Dns.GetHostEntry("time.google.com").AddressList;

            //The UDP port number assigned to NTP is 123
            var epoch = new DateTime(1900, 1, 1, 0, 0, 0, DateTimeKind.Utc); //NTP servers don't seem to be using UNIX epoch
            long now;
            var ipEndPoint = new IPEndPoint(addresses[0], 123);
            using (var socket = new Socket(addresses[0].AddressFamily, SocketType.Dgram, ProtocolType.Udp))
            {
                //Stops code hang if NTP is blocked
                socket.ReceiveTimeout = 3000;

                socket.Connect(ipEndPoint);

                timer.Start();

                socket.Send(ntpData);
                socket.Receive(ntpData);

                timer.Stop();
                now = (long)DateTimeOffset.Now.Subtract(epoch).TotalMilliseconds;
                socket.Close();
            }

            ulong intPart = BitConverter.ToUInt32(ntpData, 40);
            ulong fractPart = BitConverter.ToUInt32(ntpData, 44);

            //Convert From big-endian to little-endian
            if (BitConverter.IsLittleEndian)
            {
                uint SwapEndianness(ulong x)
                {
                    return (uint)(((x & 0x000000ff) << 24) +
                                   ((x & 0x0000ff00) << 8) +
                                   ((x & 0x00ff0000) >> 8) +
                                   ((x & 0xff000000) >> 24));
                }

                intPart = SwapEndianness(intPart);
                fractPart = SwapEndianness(fractPart);
            }

            var serverTimeInResponse = (intPart * 1000) + ((fractPart * 1000) / 0x100000000L);
            var hrtt = (ulong)(timer.ElapsedMilliseconds / 2); // hrtt = half round trip time

            // estimate that the current server time as the time in the response + half the round trip time
            var estimatedServerTimeNow = serverTimeInResponse + hrtt;
            LocalClockOffsetMs = (int)((long)estimatedServerTimeNow - now);

            Initialized = true;
        }
        catch
        {
            // TODO: The above clock synch code can sometimes fail. We are unsure why but currently we just fallback
            // and assume the local player's clock is set correctly. If it isn't timers will look incorrect.
            Initialized = true;
        }
    }

    private static void ComputeLocalClockOffset_GameServer()
    {
        throw new Exception("Game server doesn't support NTP yet. Use ComputeLocalClockOffset_Google");
        /*int totalOffset = 0;
        int calls = 10;
        var url = $"{ServerManager.HttpUrl}/servertime";

        for (int i = 0; i < calls + 1; i++)
        {
            try
            {
                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);

                Stopwatch timer = new Stopwatch();

                timer.Start();
                HttpWebResponse response = (HttpWebResponse)request.GetResponse();
                if (response.StatusCode != HttpStatusCode.OK)
                {
                    Debug.LogError($"{response.StatusCode}. Failed to retrieve server time");
                    continue;
                }
                string result;
                using (var reader = new System.IO.StreamReader(response.GetResponseStream()))
                {
                    result = reader.ReadToEnd();
                }
                var serverTimeInResponse = long.Parse(result);

                response.Close();
                var now = DateTimeOffset.Now.ToUnixTimeMilliseconds();
                timer.Stop();

                if (i != 0) // Skip the first call because of JIT adding extra latency
                {
                    var hrtt = (int)(timer.ElapsedMilliseconds / 2); // hrtt = half round trip time

                    // estimate that the current server time as the time in the response + half the round trip time
                    var estimatedServerTimeNow = serverTimeInResponse + hrtt;
                    totalOffset += (int)(estimatedServerTimeNow - now);
                }
            }
            catch
            {
                Debug.LogWarning($"Server time interrupted after {calls} calls. Value might not be as accurate.");
                break;
            }
            Thread.Sleep(100);
        }

        LocalClockOffsetMs = totalOffset / calls;*/
    }
}