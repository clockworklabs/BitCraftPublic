using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace BitCraft
{
    /// <summary>
    /// Reports abnormal disconnections from the game servers to the API server so they can be
    /// correlated across players (time/IP/error) when investigating mass-disconnect events.
    /// The API server lives in a different data center than the game servers, so it is usually
    /// still reachable when the game connection dies. Reports that fail to send (e.g. the
    /// client's network is fully down) are queued and re-sent after the next successful connect.
    /// </summary>
    public static class DisconnectReporter
    {
        private const int MaxQueuedReports = 20;
        private const int MaxErrorDetailLength = 2000;
        private const int MaxErrorLength = 128;

        private static readonly List<DisconnectReport> PendingReports = new();
        private static readonly Dictionary<string, float> ConnectTimeByModule = new();

        public static void NotifyConnected(string moduleName)
        {
            if (!string.IsNullOrEmpty(moduleName))
            {
                ConnectTimeByModule[moduleName] = Time.realtimeSinceStartup;
            }

            FlushPendingReports();
        }

        public static void ReportDisconnect(string moduleName, Exception error)
        {
            if (error == null)
            {
                return; //Clean close (e.g. client-initiated disconnect), nothing to investigate
            }

            Send(BuildReport(moduleName, ClassifyError(error), error));
        }

        public static void ReportConnectError(Exception error)
        {
            Send(BuildReport(null, ClassifyConnectError(error), error));
        }

        private static DisconnectReport BuildReport(string moduleName, string error, Exception exception)
        {
            var errorDetail = exception?.ToString();
            double? connectionDurationSeconds = null;
            if (moduleName != null && ConnectTimeByModule.TryGetValue(moduleName, out var connectTime))
            {
                connectionDurationSeconds = Time.realtimeSinceStartup - connectTime;
                ConnectTimeByModule.Remove(moduleName);
            }

            if (errorDetail != null && errorDetail.Length > MaxErrorDetailLength)
            {
                errorDetail = errorDetail.Substring(0, MaxErrorDetailLength);
            }

            return new DisconnectReport
            {
                occurredAtUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                identity = SpacetimeService.Identity.ToString(),
                error = error,
                errorDetail = errorDetail,
                closeCode = ExtractCloseCode(exception),
                nativeErrorCode = ExtractNativeErrorCode(exception),
                hresult = exception?.HResult,
                moduleName = moduleName,
                platform = Application.platform.ToString(),
                buildNumber = BuildVersion.StaticBuildNumber,
                connectionDurationSeconds = connectionDurationSeconds,
                internetReachability = Application.internetReachability.ToString(),
                reportedAfterReconnect = false
            };
        }

        //Most connect failures reach us as a bare `new Exception(text)` built by the SDK (WebSocket.cs Connect):
        //it catches the WebSocketException, formats the cause into a human-readable blob and throws the chain
        //away, so the real reason ("Connection refused", "No such host is known") only exists as text.
        //These read the cause back out of that blob, most specific line first.
        private static readonly Regex[] SdkCauseRegexes =
        {
            new(@"^InnerException Message: (\S.*)$", RegexOptions.Multiline | RegexOptions.Compiled), //"...Success" blob
            new(@"^Exception message: (\S.*)$", RegexOptions.Multiline | RegexOptions.Compiled), //"connection failed" blob
            new(@"^Message: (\S.*)$", RegexOptions.Multiline | RegexOptions.Compiled) //outer message of the "...Success" blob
        };

        private static string ClassifyConnectError(Exception error)
        {
            //DNS/unreachable failures are passed through unwrapped, so the exception chain is intact there
            var socketException = FindException<System.Net.Sockets.SocketException>(error);
            if (socketException != null)
            {
                return Shorten(socketException.Message);
            }

            var message = error?.Message;
            if (!string.IsNullOrEmpty(message))
            {
                foreach (var regex in SdkCauseRegexes)
                {
                    var match = regex.Match(message);
                    if (match.Success)
                    {
                        return Shorten(match.Groups[1].Value);
                    }
                }
            }

            return "connect_error";
        }

        private static string Shorten(string message)
        {
            var trimmed = message.Trim();
            return trimmed.Length <= MaxErrorLength ? trimmed : trimmed.Substring(0, MaxErrorLength);
        }

        private static string ClassifyError(Exception error)
        {
            //The SDK only surfaces close codes inside the exception message text, so the message
            //is kept in errorDetail and this is just a coarse category
            if (error is System.Net.WebSockets.WebSocketException webSocketException)
            {
                //Same empty-WebSocketException case as above, e.g. the connection dropping mid-session
                if (webSocketException.WebSocketErrorCode == System.Net.WebSockets.WebSocketError.Success)
                {
                    var socketException = FindException<System.Net.Sockets.SocketException>(error);
                    if (socketException != null)
                    {
                        return $"socket_{{0}}|~{socketException.SocketErrorCode}";
                    }
                }

                return $"websocket_{{0}}|~{webSocketException.WebSocketErrorCode}";
            }

            // Older SDK versions wrapped connection rejections in WebSocketException.
            if (error.InnerException is System.Net.WebSockets.WebSocketException innerWebSocketException)
            {
                return $"rejected_{{0}}|~{innerWebSocketException.WebSocketErrorCode}";
            }

            return error.GetType().Name;
        }

        //The outermost WebSocketException usually carries no code at all, so prefer the inner SocketException.
        //SocketErrorCode is the Winsock-style value on every platform (ConnectionRefused = 10061,
        //TimedOut = 10060, ConnectionReset = 10054), unlike NativeErrorCode which is the raw errno on Unix
        private static int? ExtractNativeErrorCode(Exception error)
        {
            var socketException = FindException<System.Net.Sockets.SocketException>(error);
            if (socketException != null)
            {
                return (int)socketException.SocketErrorCode;
            }

            var webSocketException = FindException<System.Net.WebSockets.WebSocketException>(error);
            if (webSocketException != null && webSocketException.NativeErrorCode != 0)
            {
                return webSocketException.NativeErrorCode;
            }

            return null;
        }

        private static T FindException<T>(Exception error) where T : Exception
        {
            for (var e = error; e != null; e = e.InnerException)
            {
                if (e is T match)
                {
                    return match;
                }
            }

            return null;
        }

        //The SDK does not expose the WebSocket close code structurally, only embedded in the message text:
        //Formats include "(1006) ...", "WebSocket closed with code 1006: ...", and "WebSocket closed (4000): ...".
        private static readonly Regex CloseCodeRegex = new(@"(?:^\(|closed \(|closed with code )(?<code>\d{3,4})\b", RegexOptions.Compiled);

        private static int? ExtractCloseCode(Exception error)
        {
            for (var e = error; e != null; e = e.InnerException)
            {
                var match = CloseCodeRegex.Match(e.Message);
                if (!match.Success)
                {
                    continue;
                }

                var group = match.Groups["code"];
                if (int.TryParse(group.Value, out var code) && code >= 1000 && code <= 4999)
                {
                    return code;
                }
            }

            return null;
        }

        private static async void Send(DisconnectReport report)
        {
            try
            {
                var response = await ApiServerManager.ReportDisconnect(report);
                if (response.HasError)
                {
                    Log.Info($"Failed to report disconnect ({response.ErrorMessage}), queued for retry after reconnect");
                    Queue(report);
                }
            }
            catch (Exception e)
            {
                Log.Exception(e);
            }
        }

        private static void Queue(DisconnectReport report)
        {
            if (PendingReports.Count < MaxQueuedReports)
            {
                PendingReports.Add(report);
            }
        }

        private static async void FlushPendingReports()
        {
            if (PendingReports.Count == 0)
            {
                return;
            }

            var reports = new List<DisconnectReport>(PendingReports);
            PendingReports.Clear();

            foreach (var report in reports)
            {
                report.reportedAfterReconnect = true;
                try
                {
                    var response = await ApiServerManager.ReportDisconnect(report);
                    if (response.HasError)
                    {
                        Queue(report);
                    }
                }
                catch (Exception e)
                {
                    Log.Exception(e);
                }
            }
        }
    }
}