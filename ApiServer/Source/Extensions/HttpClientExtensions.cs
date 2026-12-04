namespace ApiServer;

public static class HttpClientExtensions
{
    public static async Task<HttpResponseMessage?> TryGetAsync(this HttpClient httpClient, string? requestUri, ILogger logger)
    {
        try
        {
            return await httpClient.GetAsync(requestUri);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Get request failed");
            return null;
        }
    }

    public static async Task<HttpResponseMessage?> TryPostAsync(this HttpClient httpClient, string? requestUri, HttpContent? content, ILogger logger)
    {
        try
        {
            return await httpClient.PostAsync(requestUri, content);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Post request failed");
            return null;
        }
    }
}