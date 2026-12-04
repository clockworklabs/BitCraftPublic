using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace ApiServer.Config;

public class AppSettingsValidator : IValidateOptions<AppSettings>
{
    public ValidateOptionsResult Validate(string? name, AppSettings appSettings)
    {
        if (appSettings.EnableEmailAuthentication)
        {
            if (string.IsNullOrWhiteSpace(appSettings.SendGridApiKey))
            {
                return ValidateOptionsResult.Fail($"{nameof(appSettings.SendGridApiKey)} AppSetting is required.");
            }
        }

        if (appSettings.EnableEmailAuthentication || appSettings.EnablePostgres)
        {
            if (string.IsNullOrWhiteSpace(appSettings.PostgresConnectionString))
            {
                return ValidateOptionsResult.Fail($"{nameof(appSettings.PostgresConnectionString)} AppSetting is required.");
            }

            if (string.IsNullOrWhiteSpace(appSettings.PostgresEncryptionKey))
            {
                return ValidateOptionsResult.Fail($"{nameof(appSettings.PostgresEncryptionKey)} AppSetting is required.");
            }

            if (appSettings.HexiteShardsItemId <= 0)
            {
                return ValidateOptionsResult.Fail($"{nameof(appSettings.HexiteShardsItemId)} AppSetting is required.");
            }
        }

        if (appSettings.EnableSteamAuthentication || appSettings.EnableSteamMicrotransactions)
        {
            if (string.IsNullOrWhiteSpace(appSettings.SteamApiKey))
            {
                return ValidateOptionsResult.Fail($"{nameof(appSettings.SteamApiKey)} AppSetting is required.");
            }

            if (appSettings.SteamAppId == 0)
            {
                return ValidateOptionsResult.Fail($"{nameof(appSettings.SteamAppId)} AppSetting is required.");
            }
        }

        // Interpolated into SQL, so only allow plain identifiers
        if (!Regex.IsMatch(appSettings.StagedPremiumPurchasesTable, "^[a-z_][a-z0-9_]*$"))
        {
            return ValidateOptionsResult.Fail($"{nameof(appSettings.StagedPremiumPurchasesTable)} AppSetting must be a lowercase table name.");
        }

        return ValidateOptionsResult.Success;
    }
}