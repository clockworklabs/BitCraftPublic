using System;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using BitCraft.Spacetime;
using SpacetimeDB;
using UnityEngine;
using Ping = UnityEngine.Ping;

namespace BitCraft.DeveloperTools
{
    public class SpacetimeDBStatsTool : IDeveloperTool
    {
        public bool IsEnabled { get; private set; }
        string IDeveloperTool.Name => nameof(SpacetimeDBStatsTool);
        KeyCode IDeveloperTool.Hotkey => KeyCode.F9;
        bool IDeveloperTool.MustEnableInSettings => true;

        private Ping _ping;

        public SpacetimeDBStatsTool()
        {

        }

        void IDeveloperTool.OnToggle()
        {
            IsEnabled = !IsEnabled;
            if (IsEnabled)
            {
                OnEnable();
            }
            else
            {
                OnDisable();
            }
        }

        void OnEnable()
        {
            var serverString = GameInitializer.Shared.RegionConnectionInfo.Host;
            Debug.Log($"server: {serverString}");
            if (serverString.IndexOf("://") >= 0)
            {
                serverString = serverString.Substring(serverString.IndexOf("://") + 3);
            }
            if (serverString.IndexOf(":") >= 0)
            {
                serverString = serverString.Substring(0, serverString.IndexOf(":"));
            }
            // NOTE: I believe this is synchronous, which is.. not ideal.
            var ent = Dns.GetHostEntry(serverString);
            var ip = ent.AddressList.FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork);
            _ping = new Ping(ip.ToString());
        }

        void OnDisable()
        {

        }

        void PingGUI(out string text, out Color color)
        {
            if (_ping == null)
            {
                text = "Loading..";
                color = Color.yellow;
                return;
            }
            var server_text = $"{GameInitializer.Shared.RegionConnectionInfo.Host} ({_ping.ip})";
            text = $"Ping to {server_text}: ";
            if (!_ping.isDone)
            {
                text += "...";
                color = Color.yellow;
                return;
            }
            var time_ms = _ping.time;
            text += $"{time_ms}ms";
            color = time_ms < 200 ? Color.green : Color.yellow;
        }

        public void DoUpdate() { }
        public void DoGUI()
        {
            var textSize = Mathf.RoundToInt(Screen.height * 0.85f / 35);

            int DrawText(int context, string text, Color color)
            {
                GUI.Label(new Rect(10, context, Screen.width, textSize), text, new GUIStyle { fontSize = textSize, normal = { textColor = color } });
                return context + textSize;
            }

            int DisplayTrackerInfo(int context, int seconds, NetworkRequestTracker tracker, Func<object, string> metaFormatter, bool min = true)
            {
                if (tracker.GetMinMaxTimes(seconds) is { } minMax)
                {
                    if (min)
                    {
                        context = DrawText(context, $"\t{seconds}s min: {minMax.Min.Duration.TotalMilliseconds:F1}ms {metaFormatter(minMax.Min.Metadata)}", Color.green);
                    }
                    context = DrawText(context, $"\t{seconds}s max: {minMax.Max.Duration.TotalMilliseconds:F1}ms {metaFormatter(minMax.Max.Metadata)}", Color.green);
                }
                return context;
            }

            if (IsEnabled)
            {
                if (SpacetimeService.conn == null || !SpacetimeService.conn.IsActive)
                {
                    DrawText(30, "Please connect to SpacetimeDB!", Color.red);
                }
                else
                {
                    var stats = SpacetimeService.conn.stats;
                    PingGUI(out string pingText, out Color pingColor);
                    var context = DrawText(30, pingText, pingColor);
                    context = DrawText(context, "Reducer Latency (called by us) (send -> receive):", Color.green);
                    context = DisplayTrackerInfo(context, 1, stats.ReducerRequestTracker, x => $"reducer={x}");
                    context = DisplayTrackerInfo(context, 15, stats.ReducerRequestTracker, x => $"reducer={x}");
                    context = DisplayTrackerInfo(context, 60, stats.ReducerRequestTracker, x => $"reducer={x}");
                    context = DrawText(context, $"\tReducers awaiting response: {stats.ReducerRequestTracker.GetRequestsAwaitingResponse()}", Color.green);
                    context = DrawText(context, "Subscription Latency (send -> receive):", Color.green);
                    context = DisplayTrackerInfo(context, 15, stats.SubscriptionRequestTracker, x => "");
                    context = DisplayTrackerInfo(context, 120, stats.SubscriptionRequestTracker, x => "");
                    context = DrawText(context, $"\tSubscriptions awaiting response: {stats.SubscriptionRequestTracker.GetRequestsAwaitingResponse()}", Color.green);
                    context = DrawText(context, "Reducer Execution Times (host-side):", Color.green);
                    context = DisplayTrackerInfo(context, 1, stats.AllReducersTracker, x => $"type={x}");
                    context = DisplayTrackerInfo(context, 15, stats.AllReducersTracker, x => $"type={x}");
                    context = DisplayTrackerInfo(context, 60, stats.AllReducersTracker, x => $"type={x}");
                    context = DrawText(context, "Parse Queue Latency (receive -> parse):", Color.green);
                    context = DisplayTrackerInfo(context, 1, stats.ParseMessageQueueTracker, x => $"type={x}", false);
                    context = DisplayTrackerInfo(context, 15, stats.ParseMessageQueueTracker, x => $"type={x}", false);
                    context = DisplayTrackerInfo(context, 60, stats.ParseMessageQueueTracker, x => $"type={x}", false);
                    context = DrawText(context, $"\tParse Queue Length: {stats.ParseMessageQueueTracker.GetRequestsAwaitingResponse()}", Color.green);
                    context = DrawText(context, "Parse Latency (parse):", Color.green);
                    context = DisplayTrackerInfo(context, 1, stats.ParseMessageTracker, x => $"type={x}", false);
                    context = DisplayTrackerInfo(context, 15, stats.ParseMessageTracker, x => $"type={x}", false);
                    context = DisplayTrackerInfo(context, 60, stats.ParseMessageTracker, x => $"type={x}", false);
                    context = DrawText(context, "Apply Queue Latency (parse -> apply):", Color.green);
                    context = DisplayTrackerInfo(context, 1, stats.ApplyMessageQueueTracker, x => $"type={x}");
                    context = DisplayTrackerInfo(context, 15, stats.ApplyMessageQueueTracker, x => $"type={x}");
                    context = DisplayTrackerInfo(context, 60, stats.ApplyMessageQueueTracker, x => $"type={x}");
                    context = DrawText(context, $"\tApply Queue Length: {stats.ApplyMessageQueueTracker.GetRequestsAwaitingResponse()}", Color.green);
                    context = DrawText(context, "Apply Latency (apply):", Color.green);
                    context = DisplayTrackerInfo(context, 1, stats.ApplyMessageTracker, x => $"type={x}");
                    context = DisplayTrackerInfo(context, 15, stats.ApplyMessageTracker, x => $"type={x}");
                    context = DisplayTrackerInfo(context, 60, stats.ApplyMessageTracker, x => $"type={x}");

                    context = DrawText(context, "One-off Latency (send -> parse -> apply):", Color.green);
                    context = DisplayTrackerInfo(context, 15, stats.OneOffRequestTracker, x => "");
                    context = DisplayTrackerInfo(context, 120, stats.OneOffRequestTracker, x => "");
                    context = DrawText(context, $"\tOne-off requests awaiting response: {stats.OneOffRequestTracker.GetRequestsAwaitingResponse()}", Color.green);

                }
            }
        }
    }
}