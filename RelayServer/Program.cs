using NLog;
using SpacetimeDB;

namespace BitCraft
{
	internal class Program
	{
		static void Main(string[] args)
		{
			ConfigureLogger();
			Config.Init(args);
			TypeConverter.Init();
            Metrics.Init();
			SpacetimeService.Init();

			while (true)
			{
				System.Threading.Thread.Sleep(100);
			}
		}

		private static void ConfigureLogger()
		{
			LogManager.Setup().LoadConfiguration(cfg =>
			{
				#region Targets
				new DirectoryInfo("LogsVerbose").Create();
				new DirectoryInfo("Logs").Create();
				var targetFileVerbose = new NLog.Targets.FileTarget("verbose")
				{
					FileName = "LogsVerbose/log.txt",
					KeepFileOpen = true,
					ArchiveFileName = "LogsVerbose/log_{####}.txt",
					ArchiveNumbering = NLog.Targets.ArchiveNumberingMode.DateAndSequence,
					ArchiveEvery = NLog.Targets.FileArchivePeriod.Monday,
					ArchiveOldFileOnStartup = true,
					Layout = new NLog.Layouts.SimpleLayout("${longdate} ${level:uppercase=true}: ${message} ${exception:format=tostring}"),
				};
				var targetFileDefault = new NLog.Targets.FileTarget("default")
				{
					FileName = "Logs/log.txt",
					KeepFileOpen = true,
					ArchiveFileName = "Logs/log_{####}.txt",
					ArchiveNumbering = NLog.Targets.ArchiveNumberingMode.DateAndSequence,
					ArchiveEvery = NLog.Targets.FileArchivePeriod.Monday,
					ArchiveOldFileOnStartup = true,
					Layout = new NLog.Layouts.SimpleLayout("${longdate} ${level:uppercase=true}: ${message} ${exception:format=tostring}"),
				};
				var targetConsole = new NLog.Targets.ColoredConsoleTarget("console")
				{
					Layout = "${longdate} ${level:uppercase=true}: ${message} ${exception:format=tostring}"
				};
				#endregion

				#region Rules
				//Write all logs to verbose file
				cfg.Configuration.AddRule(new NLog.Config.LoggingRule("*", NLog.LogLevel.Trace, NLog.LogLevel.Fatal, targetFileVerbose));
				//Write critical and own logs to file and console
				cfg.Configuration.AddRule(new NLog.Config.LoggingRule("*", NLog.LogLevel.Info, NLog.LogLevel.Fatal, targetFileDefault));
				cfg.Configuration.AddRule(new NLog.Config.LoggingRule("*", NLog.LogLevel.Info, NLog.LogLevel.Fatal, targetConsole));
				#endregion
			});
		}
	}
}
