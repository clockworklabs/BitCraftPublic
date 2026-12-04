using System.Collections.Generic;
using System.Net;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Networking;

namespace BitCraft
{
    public static class ApiServerManager
    {
        #region Private Methods

        private static string GetSingleStringValue(UnityWebRequest webRequest) => webRequest.downloadHandler.text.Trim('"');

        #endregion

        #region Public Methods

        public static async Task<APIResponse<(bool emailAuthenticationEnabled, bool steamAuthenticationEnabled)>> GetConfig()
        {
            var taskCompletionSource = new TaskCompletionSource<APIResponse<(bool, bool)>>();
            var webRequest = UnityWebRequest.Get($"{UserPrefs.ApiServerUrl}/config-get");
            webRequest.timeout = 10;

            webRequest.SendWebRequest().completed += _ =>
            {
                if (webRequest.result != UnityWebRequest.Result.Success)
                {
                    taskCompletionSource.SetResult(APIResponse<(bool, bool)>.Error(webRequest));
                    return;
                }

                var response = JsonConvert.DeserializeObject<Dictionary<string, string>>(webRequest.downloadHandler.text);
                if (!response.TryGetValue("emailAuthenticationEnabled", out var emailAuthenticationEnabledStr) ||
                    !response.TryGetValue("steamAuthenticationEnabled", out var steamAuthenticationEnabledStr) ||
                    !bool.TryParse(emailAuthenticationEnabledStr, out var emailAuthenticationEnabled) ||
                    !bool.TryParse(steamAuthenticationEnabledStr, out var steamAuthenticationEnabled))
                {
                    taskCompletionSource.SetResult(APIResponse<(bool, bool)>.Error("Failed to parse features"));
                    return;
                }

                taskCompletionSource.SetResult(APIResponse<(bool, bool)>.Ok((emailAuthenticationEnabled, steamAuthenticationEnabled)));
            };

            return await taskCompletionSource.Task;
        }

        public static async Task<APIResponse<bool>> CanSignIn(string authToken, string platform, uint buildNumber)
        {
            var taskCompletionSource = new TaskCompletionSource<APIResponse<bool>>();
            var webRequest = UnityWebRequest.Get($"{UserPrefs.ApiServerUrl}/status/can-sign-in?authToken={authToken}&platform={platform}&buildNumber={buildNumber}");
            webRequest.timeout = 10;

            webRequest.SendWebRequest().completed += _ =>
            {
                if (webRequest.result != UnityWebRequest.Result.Success)
                {
                    taskCompletionSource.SetResult(APIResponse<bool>.Error(webRequest));
                    return;
                }

                taskCompletionSource.SetResult(APIResponse<bool>.Ok(true));
            };

            return await taskCompletionSource.Task;
        }

        public static async Task<APIResponse<bool>> RequestAccessCode(string email)
        {
            var taskCompletionSource = new TaskCompletionSource<APIResponse<bool>>();
            var encodedEmail = WebUtility.UrlEncode(email);
            var webRequest = UnityWebRequest.Post($"{UserPrefs.ApiServerUrl}/authentication/request-access-code?email={encodedEmail}", new WWWForm());
            webRequest.timeout = 10;

            webRequest.SendWebRequest().completed += _ =>
            {
                if (webRequest.result != UnityWebRequest.Result.Success)
                {
                    taskCompletionSource.SetResult(APIResponse<bool>.Error(webRequest));
                    return;
                }

                taskCompletionSource.SetResult(APIResponse<bool>.Ok(true));
            };

            return await taskCompletionSource.Task;
        }

        public static async Task<APIResponse<string>> Authenticate(string email, string accessCode)
        {
            var encodedEmail = WebUtility.UrlEncode(email);
            var taskCompletionSource = new TaskCompletionSource<APIResponse<string>>();
            var webRequest = UnityWebRequest.Post($"{UserPrefs.ApiServerUrl}/authentication/authenticate?email={encodedEmail}&accessCode={accessCode.ToUpperInvariant()}", new WWWForm());
            webRequest.timeout = 10;

            webRequest.SendWebRequest().completed += _ =>
            {
                if (webRequest.result != UnityWebRequest.Result.Success)
                {
                    taskCompletionSource.SetResult(APIResponse<string>.Error(webRequest));
                    return;
                }

                taskCompletionSource.SetResult(APIResponse<string>.Ok(GetSingleStringValue(webRequest)));
            };

            return await taskCompletionSource.Task;
        }

        public static async Task<APIResponse<string>> AuthenticateWithoutEmail(string authTicket)
        {
            var taskCompletionSource = new TaskCompletionSource<APIResponse<string>>();
            var webRequest = UnityWebRequest.Post($"{UserPrefs.ApiServerUrl}/authentication/authenticate-without-email?authTicket={authTicket}", new WWWForm());
            webRequest.timeout = 10;

            webRequest.SendWebRequest().completed += _ =>
            {
                if (webRequest.result != UnityWebRequest.Result.Success)
                {
                    taskCompletionSource.SetResult(APIResponse<string>.Error(webRequest));
                    return;
                }

                taskCompletionSource.SetResult(APIResponse<string>.Ok(GetSingleStringValue(webRequest)));
            };

            return await taskCompletionSource.Task;
        }

        public static async Task<APIResponse<bool>> AuthenticateSteam(string email, string authTicket)
        {
            var taskCompletionSource = new TaskCompletionSource<APIResponse<bool>>();
            var encodedEmail = WebUtility.UrlEncode(email);
            var webRequest = UnityWebRequest.Post($"{UserPrefs.ApiServerUrl}/authentication/authenticate-steam?email={encodedEmail}&authTicket={authTicket}", new WWWForm());
            webRequest.timeout = 10;

            webRequest.SendWebRequest().completed += _ =>
            {
                if (webRequest.result != UnityWebRequest.Result.Success)
                {
                    taskCompletionSource.SetResult(APIResponse<bool>.Error(webRequest));
                    return;
                }

                taskCompletionSource.SetResult(APIResponse<bool>.Ok(true));
            };

            return await taskCompletionSource.Task;
        }

#if !BITCRAFT_PRODUCTION
        public static async Task<APIResponse<string>> Impersonate(string authToken, string email)
        {
            var encodedEmail = WebUtility.UrlEncode(email);
            var taskCompletionSource = new TaskCompletionSource<APIResponse<string>>();
            var webRequest = UnityWebRequest.Post($"{UserPrefs.ApiServerUrl}/authentication/impersonate?authToken={authToken}&email={encodedEmail}", new WWWForm());
            webRequest.timeout = 10;

            webRequest.SendWebRequest().completed += _ =>
            {
                if (webRequest.result != UnityWebRequest.Result.Success)
                {
                    taskCompletionSource.SetResult(APIResponse<string>.Error(webRequest));
                    return;
                }

                taskCompletionSource.SetResult(APIResponse<string>.Ok(GetSingleStringValue(webRequest)));
            };

            return await taskCompletionSource.Task;
        }
#endif

        public static async Task<APIResponse<(string uri, string name)>> GetGlobalModuleConnectionInfo()
        {
            var taskCompletionSource = new TaskCompletionSource<APIResponse<(string, string)>>();
            var webRequest = UnityWebRequest.Get($"{UserPrefs.ApiServerUrl}/global-module/get-connection-info");
            webRequest.timeout = 10;

            webRequest.SendWebRequest().completed += _ =>
            {
                if (webRequest.result != UnityWebRequest.Result.Success)
                {
                    taskCompletionSource.SetResult(APIResponse<(string, string)>.Error(webRequest));
                    return;
                }

                var response = JsonConvert.DeserializeObject<Dictionary<string, string>>(webRequest.downloadHandler.text);
                if (!response.TryGetValue("uri", out var uri) || !response.TryGetValue("name", out var name))
                {
                    taskCompletionSource.SetResult(APIResponse<(string, string)>.Error("Failed to parse global connection info"));
                    return;
                }

                taskCompletionSource.SetResult(APIResponse<(string, string)>.Ok((uri, name)));
            };

            return await taskCompletionSource.Task;
        }

        public static async Task<APIResponse<bool>> ItemPurchaseStart(string authToken, int itemId, string language)
        {
            var taskCompletionSource = new TaskCompletionSource<APIResponse<bool>>();
            var webRequest = UnityWebRequest.Post($"{UserPrefs.ApiServerUrl}/hexite-exchange/item-purchase-start?authToken={authToken}&itemId={itemId}&language={language}", new WWWForm());
            webRequest.timeout = 10;

            webRequest.SendWebRequest().completed += _ =>
            {
                if (webRequest.result != UnityWebRequest.Result.Success)
                {
                    taskCompletionSource.SetResult(APIResponse<bool>.Error(webRequest));
                    return;
                }

                taskCompletionSource.SetResult(APIResponse<bool>.Ok(true));
            };

            return await taskCompletionSource.Task;
        }

        public static async Task<APIResponse<bool>> ItemPurchaseFinish(ulong orderId, bool hasAuthorized)
        {
            var taskCompletionSource = new TaskCompletionSource<APIResponse<bool>>();
            var webRequest = UnityWebRequest.Post($"{UserPrefs.ApiServerUrl}/hexite-exchange/item-purchase-finish?orderId={orderId}&hasAuthorized={hasAuthorized}", new WWWForm());
            webRequest.timeout = 10;

            webRequest.SendWebRequest().completed += _ =>
            {
                if (webRequest.result != UnityWebRequest.Result.Success)
                {
                    taskCompletionSource.SetResult(APIResponse<bool>.Error(webRequest));
                    return;
                }

                taskCompletionSource.SetResult(APIResponse<bool>.Ok(true));
            };

            return await taskCompletionSource.Task;
        }

        public static async Task<APIResponse<bool>> ChangeEmail(string email, string accessCode, string authTicket)
        {
            var encodedEmail = WebUtility.UrlEncode(email);
            var taskCompletionSource = new TaskCompletionSource<APIResponse<bool>>();
            var webRequest = UnityWebRequest.Post($"{UserPrefs.ApiServerUrl}/website-user/update-email?email={encodedEmail}&accessCode={accessCode.ToUpperInvariant()}&authTicket={authTicket}", new WWWForm());
            webRequest.timeout = 10;

            webRequest.SendWebRequest().completed += _ =>
            {
                if (webRequest.result != UnityWebRequest.Result.Success)
                {
                    taskCompletionSource.SetResult(APIResponse<bool>.Error(webRequest));
                    return;
                }

                taskCompletionSource.SetResult(APIResponse<bool>.Ok(true));
            };

            return await taskCompletionSource.Task;
        }

        public static async Task<APIResponse<bool>> ReportDisconnect(DisconnectReport report)
        {
            var taskCompletionSource = new TaskCompletionSource<APIResponse<bool>>();
            var json = JsonConvert.SerializeObject(report);
            var webRequest = new UnityWebRequest($"{UserPrefs.ApiServerUrl}/client-disconnect/report", UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(json)),
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = 10
            };
            webRequest.SetRequestHeader("Content-Type", "application/json");

            webRequest.SendWebRequest().completed += _ =>
            {
                if (webRequest.result != UnityWebRequest.Result.Success)
                {
                    taskCompletionSource.SetResult(APIResponse<bool>.Error(webRequest));
                    return;
                }

                taskCompletionSource.SetResult(APIResponse<bool>.Ok(true));
            };

            return await taskCompletionSource.Task;
        }

        public static async Task<APIResponse<string>> GetSupportUrl(string authToken)
        {
            var taskCompletionSource = new TaskCompletionSource<APIResponse<string>>();
            string param = string.IsNullOrWhiteSpace(authToken) ? "" : $"?authToken={WebUtility.UrlEncode(authToken)}";
            var webRequest = UnityWebRequest.Get($"{UserPrefs.ApiServerUrl}/support-portal/get-url{param}");
            webRequest.timeout = 5;

            webRequest.SendWebRequest().completed += _ =>
            {
                if (webRequest.result != UnityWebRequest.Result.Success)
                {
                    taskCompletionSource.SetResult(APIResponse<string>.Error(webRequest));
                    return;
                }

                taskCompletionSource.SetResult(APIResponse<string>.Ok(webRequest.downloadHandler.text));
            };

            return await taskCompletionSource.Task;
        }


        #endregion
    }

    #region Inner Types

    public class DisconnectReport
    {
        public long occurredAtUnixMs;
        public string identity;
        public string error;
        public string errorDetail;
        public int? closeCode;
        public int? nativeErrorCode;
        public int? hresult;
        public string moduleName;
        public string platform;
        public uint buildNumber;
        public double? connectionDurationSeconds;
        public string internetReachability;
        public bool reportedAfterReconnect;
    }

    public class APIResponse<T>
    {
        public readonly T Result;
        public readonly string ErrorMessage;
        public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

        private APIResponse(T result, string errorMessage)
        {
            Result = result;
            ErrorMessage = errorMessage;
        }

        public static APIResponse<T> Ok(T result) => new(result, string.Empty);

        public static APIResponse<T> Error(string errorMessage) => new(default, errorMessage);

        public static APIResponse<T> Error(UnityWebRequest unityWebRequest)
        {
            var text = unityWebRequest.downloadHandler.text;
            if (string.IsNullOrEmpty(text) || text.StartsWith('<'))
            {
                return new APIResponse<T>(default, unityWebRequest.error);
            }

            if (text.StartsWith('"'))
            {
                return new APIResponse<T>(default, text.Trim('"'));
            }

            if (text.StartsWith("{"))
            {
                var response = JsonConvert.DeserializeObject<Dictionary<string, string>>(text);
                if (response.TryGetValue("detail", out var detail))
                {
                    return new APIResponse<T>(default, detail);
                }
            }

            return new APIResponse<T>(default, "An unknown error has occured");
        }
    }

    #endregion
}