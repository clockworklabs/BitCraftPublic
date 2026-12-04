namespace MobMonitorClient.MobMonitor
{
    internal static class Arguments
    {
        public static string Server { get; private set; }

        public static string OverrideRegionHost { get; private set; }
        public static string GlobalModule { get; private set; }
        public static int RegionId { get; private set; }
        public static bool FrameDebug { get; private set; }
        public static int Sleep { get; private set; }
        public static int Delay { get; private set; }
        public static string PrometheusHostname { get; set; } = "localhost";
        public static int PrometheusPort { get; set; } = 0;

        internal static bool Init()
        {
            var args = Environment.GetCommandLineArgs();

            // Uncomment this to explicitely debug a region with the Mob Manager (add a single / on the line below)
            /*
            int region = 1;
            var argsStr = $"MobMonitorClient.exe {region} -server http://localhost:3000 -global-module bitcraft-global";
            args = argsStr.Split(" ");
            //*/

            for (int i = 1; i < args.Length; i++)
            {
                if (args[i].ToLower().Equals("-help"))
                {
                    Console.WriteLine("MobMonitorClient.exe [1] run mob monitor on region with id 1.");
                    Console.WriteLine("[-interior] process all interior mobs for the specified region");
                    Console.WriteLine("[-server localhost:3000] set the server host name");
                    Console.WriteLine("[-overrideRegionHost localhost:3000] override the region host url");
                    Console.WriteLine("[-global-module bitcraft] set the global module name");
                    Console.WriteLine("[-frameDebug] display average ms/frame every second");
                    Console.WriteLine("[-prometheusHostname localhost] set hostname for Prometheus server");
                    Console.WriteLine("[-prometheusPort 12040] set port for Prometheus server. If none is specified, port will be `12040 + (regionIndex * 2) + (IsInterior)`");
                    Console.WriteLine("[-delay 20 100] [-server] [-module] syncs monitor at the start of a new second and delays its call by [20]ms, with a pause of [100]ms between each cycle");
                    Console.WriteLine("[-help] display this menu");
                    return false;
                }
            }

            try
            {
                for (int i = 1; i < args.Length; i++)
                {
                    if (args[i].ToLower().Equals("-server"))
                    {
                        Server = args[++i];
                    }
                    else if (args[i].ToLower().Equals("-overrideregionhost"))
                    {
                        OverrideRegionHost = args[++i];
                    }                   
                    else if (args[i].ToLower().Equals("-global-module"))
                    {
                        GlobalModule = args[++i];
                    }
                    else if (args[i].ToLower().Equals("-frameDebug"))
                    {
                        FrameDebug = true;
                    }
                    else if (args[i].ToLower().Equals("-delay"))
                    {
                        Delay = int.Parse(args[++i]);
                        Sleep = int.Parse(args[++i]);
                    }
                    else if (args[i].ToLower().Equals("-prometheushostname"))
                    {
                        PrometheusHostname = args[++i];
                    }
                    else if (args[i].ToLower().Equals("-prometheusport"))
                    {
                        PrometheusPort = int.Parse(args[++i]);
                    }
                    else if (args[i][0] >= '0' && args[i][0] <= '9')
                    {
                        RegionId = int.Parse(args[i]);
                    }
                    else
                    {
                        Console.WriteLine($"Invalid argument {args[i]}. Use -help for help.");
                        return false;
                    }
                }
            }
            catch (Exception e)
            {
                Console.WriteLine(e.Message);
                Console.WriteLine("Invalid arguments. Use -help for help.");
                return false;
            }

            return true;
        }
    }
}