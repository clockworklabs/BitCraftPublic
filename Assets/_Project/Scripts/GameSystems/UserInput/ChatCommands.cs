using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using System.Linq;

namespace BitCraft
{
    static class ChatCommands
    {
        public static bool ProcessChatCommand(string command)
        {
            if (!command.StartsWith('/'))
            {
                return false;
            }

            var commandLower = command.ToLower();

            if (commandLower.StartsWith("/mute"))
            {
                var username = commandLower[6..];
                BlockedPlayers.Block(username);
            }
            else if (commandLower.StartsWith("/unmute"))
            {
                var username = commandLower[8..];
                BlockedPlayers.Unblock(username);
            }
            else if (commandLower == "/time")
            {
                var dayTime = (int)(ParametersDesc.Values.Daytime * DayNightCycle.NormalizedDayTime);
                var nightTime = (int)(ParametersDesc.Values.Nighttime * DayNightCycle.NormalizedNightTime);
                string output;
                if (dayTime >= 0)
                {
                    output = $"Time (Day): {{0}}s/{{1}}s | Night {{2}}s|~{dayTime}|~{ParametersDesc.Values.Daytime}|~{ParametersDesc.Values.Nighttime}";
                }
                else
                {
                    output = $"Time (Night): {{0}}s/{{1}}s | Day {{2}}s|~{nightTime}|~{ParametersDesc.Values.Nighttime}|~{ParametersDesc.Values.Daytime}";
                }
                ChatArea.GlobalState.AddSystemChat(output);
                UIState.ShowBannerNotification(output, NotificationSeverity.Info);
            }
#if !BITCRAFT_PRODUCTION
            else if (commandLower == "/toggledevexceptionindicator")
            {
                DeveloperTools.ExceptionIndicatorTool.ToggleSuppressed();
            }
#endif
            else
            {
                var emote = SpacetimeService.conn.Db.EmoteDesc.Iter().FirstOrDefault(ed => ed.CommandLine == commandLower);
                if (emote == null)
                {
                    UIState.ShowBannerNotification("Unknown command", NotificationSeverity.ActionDenied);
                    return false;
                }
                RequestManager.Shared.Emote(emote.Id, null);
            }

            return true;
        }
    }
}