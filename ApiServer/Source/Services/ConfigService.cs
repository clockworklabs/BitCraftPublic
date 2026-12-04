using ApiServer.Config;
using Microsoft.Extensions.Options;

namespace ApiServer.Services;

public class ConfigService(IOptions<AppSettings> appSettings)
{
    public IResult Get() => Results.Ok(new
    {
        emailAuthenticationEnabled = appSettings.Value.EnableEmailAuthentication,
        steamAuthenticationEnabled = appSettings.Value.EnableSteamAuthentication,
    });
}