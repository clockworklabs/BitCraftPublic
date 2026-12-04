using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Primitives;
using WorldMapClient.Source.Lib.Utils;

namespace WorldMapClientCommon.Source.WorldMap.Utilities;

public static class ConfigUtilities
{
    public static IConfiguration GetConfiguration(string[] args, Action<IConfiguration> bindAppSettings)
    {
        Logger.Info("Getting configuration...");
        var baseConfig = new ConfigurationBuilder()
                         .SetBasePath($"{AppContext.BaseDirectory}/Config")
                         .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                         .AddCommandLine(args)
                         .Build();

        // Get environment (default to "Production" if not set)
        var environment = baseConfig["Environment"];

        var fullConfig = new ConfigurationBuilder()
                         .SetBasePath($"{AppContext.BaseDirectory}/Config")
                         .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                         .AddJsonFile($"appsettings.{environment}.json", optional: true, reloadOnChange: true)
                         .AddCommandLine(args)
                         .Build();

        //update from ENV variables

        #region ENV VARIABLES

        var authToken = Environment.GetEnvironmentVariable("BITCRAFT_WMC_AUTH_TOKEN");
        if (!string.IsNullOrEmpty(authToken))
        {
            fullConfig["AuthToken"] = authToken;
        }

        var globalServer = Environment.GetEnvironmentVariable("BITCRAFT_WMC_GLOBALSERVER");
        if (!string.IsNullOrEmpty(globalServer))
        {
            fullConfig["GlobalServer"] = globalServer;
        }

        var globalModule = Environment.GetEnvironmentVariable("BITCRAFT_WMC_GLOBALMODULE");
        if (!string.IsNullOrEmpty(globalModule))
        {
            fullConfig["GlobalModule"] = globalModule;
        }

        var awsAccessKey = Environment.GetEnvironmentVariable("BITCRAFT_WMC_AWS_ACCESSKEY");
        if (!string.IsNullOrEmpty(awsAccessKey))
        {
            fullConfig["AWSSettings:AccessKey"] = awsAccessKey;
        }

        var awsSecretKey = Environment.GetEnvironmentVariable("BITCRAFT_WMC_AWS_SECRETKEY");
        if (!string.IsNullOrEmpty(awsSecretKey))
        {
            fullConfig["AWSSettings:SecretKey"] = awsSecretKey;
        }

        var awsServiceURL = Environment.GetEnvironmentVariable("BITCRAFT_WMC_AWS_SERVICE_URL");
        if (!string.IsNullOrEmpty(awsServiceURL))
        {
            fullConfig["AWSSettings:ServiceURL"] = awsServiceURL;
        }

        var awsBucketName = Environment.GetEnvironmentVariable("BITCRAFT_WMC_AWS_BUCKETNAME");
        if (!string.IsNullOrEmpty(awsBucketName))
        {
            fullConfig["AWSSettings:BucketName"] = awsBucketName;
        }

        var awsBucketDir = Environment.GetEnvironmentVariable("BITCRAFT_WMC_AWS_BUCKETDIRECTORY");
        if (!string.IsNullOrEmpty(awsBucketDir))
        {
            fullConfig["AWSSettings:BucketDirectory"] = awsBucketDir;
        }

        #endregion


        ChangeToken.OnChange(
            () => fullConfig.GetReloadToken(),
            () => bindAppSettings?.Invoke(fullConfig)
        );

        return fullConfig;
    }
}