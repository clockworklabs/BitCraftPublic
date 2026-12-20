using System.Collections.Generic;
using System.Linq;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public static class BlockedPlayers
    {
        private static Dictionary<ulong, bool> CachedValues { get; } = new();

        internal static void ClearCache() => CachedValues.Clear();

        public static bool IsBlocked(ulong entityId)
        {
            if (!CachedValues.TryGetValue(entityId, out var blocked))
            {
                blocked = SpacetimeService.global.Db.BlockedPlayerState.OwnerBlockedEntityId.Filter((Player.LocalEntityId, entityId)).Any();
                CachedValues[entityId] = blocked;
            }

            return blocked;
        }

        public static async void Block(string username)
        {
            username = username.ToLowerInvariant();
            var entityId = SpacetimeService.conn.Db.PlayerLowercaseUsernameState.UsernameLowercase.Find(username)?.EntityId;
            if (entityId == null)
            {
                var state = await SpacetimeService.global.Db.PlayerLowercaseUsernameState.RemoteQuery($"WHERE username_lowercase = '{username}'");
                entityId = state.Length > 0 ? state[0]?.EntityId : null;
            }
            if (entityId == null)
            {
                UIState.ShowBannerNotification("User not found", NotificationSeverity.Info);
                return;
            }
            Block(entityId.Value);
        }
        public static void Block(ulong entityId)
        {
            if (IsBlocked(entityId)) return;

            CachedValues[entityId] = true;
            SpacetimeService.global.Reducers.BlockPlayer(entityId);
        }

        public static void BlockWithTakeover(ulong entityId, string username = null)
        {
            if (string.IsNullOrWhiteSpace(username))
            {
                if (PlayerUsernameState.TryGet(entityId, out var state))
                {
                    username = state?.CensoredUsername;
                }
                else if (Global.PlayerUsernameState.TryGet(entityId, out var globalState))
                {
                    username = globalState?.CensoredUsername;
                }
            }

            var message = string.IsNullOrWhiteSpace(username)
                ? "Are you sure you want to mute this player in chat?"
                : $"Are you sure you want to mute {{0}} in chat?|~{I18N.DontLocalize(username)}";

            using (ManagedContext.New())
            {
                UIState.ShowTakeover(new SimpleTakeover
                {
                    title = "Mute",
                    message = message,
                    irreversible = true,
                    showCancel = true,
                    submitAction = () => Block(entityId)
                });
            }
        }

        public static async void Unblock(string username)
        {
            username = username.ToLowerInvariant();
            var entityId = SpacetimeService.conn.Db.PlayerLowercaseUsernameState.UsernameLowercase.Find(username)?.EntityId;
            if (entityId == null)
            {
                var state = await SpacetimeService.global.Db.PlayerLowercaseUsernameState.RemoteQuery($"WHERE username_lowercase = '{username}'");
                entityId = state.Length > 0 ? state[0]?.EntityId : null;
            }
            if (entityId == null)
            {
                UIState.ShowBannerNotification("User not found", NotificationSeverity.Info);
                return;
            }
            Unblock(entityId.Value);
        }
        public static void Unblock(ulong entityId)
        {
            if (!IsBlocked(entityId)) return;

            CachedValues[entityId] = false;
            SpacetimeService.global.Reducers.UnblockPlayer(entityId);
        }
    }
}
