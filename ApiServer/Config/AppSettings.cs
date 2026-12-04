using System.ComponentModel.DataAnnotations;

namespace ApiServer.Config;

public class AppSettings
{
    public bool EnableEmailAuthentication { get; set; }
    public bool EnablePostgres { get; set; }
    public bool EnableSteamAuthentication { get; set; }
    public bool EnableSteamMicrotransactions { get; set; }
    public bool EnableRealSteamPayments { get; set; }
    public bool EnableHubItemGranting { get; set; }
    public bool EnablePremiumPurchaseProcessing { get; set; }
    [Required] public string? GlobalModuleUri { get; set; }
    [Required] public string? GlobalModuleName { get; set; }
    public string? GlobalModuleAuthToken { get; set; }
    public string? HelpshiftDomain { get; set; }
    public string? HelpshiftApiKey { get; set; }
    public string? HelpshiftAppId { get; set; }
    public string? HelpshiftIdentityVerificationSecret { get; set; }
    public string? SendGridApiKey { get; set; }
    public string? PostgresConnectionString { get; set; }
    public string? PostgresEncryptionKey { get; set; }
    [Required] public string? SenderEmailAddress { get; set; }
    public string? SteamApiKey { get; set; }
    public int SteamAppId { get; set; }
    public bool RequirePermanentAppOwnership { get; set; }
    public string? DiscordAlertWebhook { get; set; }
    public string StagedPremiumPurchasesTable { get; set; } = "staged_premium_purchases";
    public int HexiteShardsItemId { get; set; }
}
