using System.Text.Json;
using ApiServer.ApiResponses;
using ApiServer.Config;

using Microsoft.Extensions.Options;

namespace ApiServer.Services;

public class SpacetimeService(IOptions<AppSettings> appSettings, HttpClient httpClient, ILogger<SpacetimeService> logger)
{
    public async Task<(string? identity, string? authToken)> GetIdentity()
    {
        var response = await httpClient.TryPostAsync($"{appSettings.Value.GlobalModuleUri}/v1/identity", null, logger);
        if (response == null || !response.IsSuccessStatusCode)
        {
            return new ValueTuple<string?, string?>(null, null);
        }

        var json = await response.Content.ReadAsStringAsync();
        var responseData = JsonSerializer.Deserialize<IdentityResponse>(json);

        return new ValueTuple<string?, string?>(responseData?.identity, responseData?.token);
    }
}