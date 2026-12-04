using System.Text.Json;

namespace BotClient.SignIn;

public class ApiServerManager
{
    private readonly HttpClient _httpClient = new();

    private static async Task<string> GetErrorMessageAsync(HttpResponseMessage response)
    {
        var content = await response.Content.ReadAsStringAsync();

        if (string.IsNullOrWhiteSpace(content))
        {
            return $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
        }

        try
        {
            var errorObj = JsonSerializer.Deserialize<Dictionary<string, string>>(content);
            return errorObj != null && errorObj.TryGetValue("detail", out var detail) ? detail : content;
        }
        catch
        {
            return content;
        }
    }

    public async Task<string> Authenticate(string email, string accessCode)
    {
        var url = $"{AppSettings.Instance.ApiServerUri}/authentication/authenticate?email={email}&accessCode={accessCode}";
        var response = await _httpClient.PostAsync(url, null);
        if (!response.IsSuccessStatusCode)
        {
            Logger.Error(await GetErrorMessageAsync(response));
            return null;
        }

        var result = await response.Content.ReadAsStringAsync();
        return result.Trim('"');
    }

    public async Task<bool> AuthenticateSteam(string email, string authTicket)
    {
        var url = $"{AppSettings.Instance.ApiServerUri}/authentication/authenticate-steam?email={email}&authTicket={authTicket}";
        var response = await _httpClient.PostAsync(url, null);
        if (!response.IsSuccessStatusCode)
        {
            Logger.Error(await GetErrorMessageAsync(response));
            return false;
        }

        return true;
    }

    public async Task<(string uri, string name)> GetGlobalModuleConnectionInfo()
    {
        var response = await _httpClient.GetAsync($"{AppSettings.Instance.ApiServerUri}/global-module/get-connection-info");
        if (!response.IsSuccessStatusCode)
        {
            Logger.Error(await GetErrorMessageAsync(response));
            return (null, null);
        }

        var json = await response.Content.ReadAsStringAsync();
        var dict = JsonSerializer.Deserialize<Dictionary<string, string>>(json);

        if (dict == null || !dict.TryGetValue("uri", out var uri) || !dict.TryGetValue("name", out var name))
        {
            throw new Exception("Failed to parse global connection info");
        }

        return (uri, name);
    }
}