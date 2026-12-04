using System.Collections.Generic;

namespace BitCraft.Global
{
    public partial class PlayerUsernameState
    {
        public string CensoredUsername => UserPrefs.ProfanityFilter && EntityId != Player.LocalEntityId ? ProfanityFilter.Censor(Username) : Username;

        public static PlayerUsernameState Get(ulong entityId) => SpacetimeService.global.Db.PlayerUsernameState.EntityId.Find(entityId);
        public static bool TryGet(ulong entityId, out PlayerUsernameState result)
        {
            result = Get(entityId);
            return result != null;
        }

        public static PlayerUsernameState FindByUsername(string username) => SpacetimeService.global.Db.PlayerUsernameState.Username.Find(username);
        public static bool TryFindByUsername(string username, out PlayerUsernameState result)
        {
            result = FindByUsername(username);
            return result != null;
        }
    }
}

namespace BitCraft.Spacetime
{
    public partial class PlayerUsernameState
    {
        public static IEnumerable<PlayerUsernameState> Enumerator => SpacetimeService.conn.Db.PlayerUsernameState.Iter();
        public string CensoredUsername => UserPrefs.ProfanityFilter && EntityId != Player.LocalEntityId ? ProfanityFilter.Censor(Username) : Username;

        public static PlayerUsernameState Get(ulong entityId) => SpacetimeService.conn.Db.PlayerUsernameState.EntityId.Find(entityId);
        public static bool TryGet(ulong entityId, out PlayerUsernameState result)
        {
            result = Get(entityId);
            return result != null;
        }

        public static PlayerUsernameState FindByUsername(string username) => SpacetimeService.conn.Db.PlayerUsernameState.Username.Find(username);
        public static bool TryFindByUsername(string username, out PlayerUsernameState result)
        {
            result = FindByUsername(username);
            return result != null;
        }
    }
}