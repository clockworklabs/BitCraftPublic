using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BitCraft
{
    static class Config
	{
		public static ConfigData Data = new ConfigData();

		public static void Init(string[] cmdArgs)
		{
			var baseConfig = new ConfigurationBuilder()
				.SetBasePath($"{AppContext.BaseDirectory}/Config")
				.AddJsonFile($"config.json", optional: false, reloadOnChange: false)
				.AddEnvironmentVariables("BITCRAFT_RELAY_")
				.AddCommandLine(cmdArgs)
				.Build();

			var environment = baseConfig["Environment"];
			var fullConfig = new ConfigurationBuilder()
				.SetBasePath($"{AppContext.BaseDirectory}/Config")
				.AddJsonFile($"config.json", optional: false, reloadOnChange: false)
				.AddJsonFile($"config.{environment}.json", optional: true, reloadOnChange: false)
				.AddEnvironmentVariables("BITCRAFT_RELAY_")
				.AddCommandLine(cmdArgs)
				.Build();

			fullConfig.Bind(Data);
            //Data.MessageDelay = 5000;

			var log = NLog.LogManager.GetLogger("Config");
			log.Info("Config loaded");
			log.Info("  " + Data.GlobalModule);
		}
	}

	public struct ConfigModuleInfo
	{
		public byte Id { get; set; }
		public string Host { get; set; }
		public string Module { get; set; }

		public override string ToString()
		{
			return $"Module {Id} - {Host} - {Module}";
		}
	}

	public class ConfigData
	{
		public string AuthToken { get; set; }
		public string Environment { get; set; }
		public ConfigModuleInfo GlobalModule { get; set; }
        public int MessageDelay { get; set; }
        public string PrometheusHostname { get; set; } = "localhost";
	}
}
