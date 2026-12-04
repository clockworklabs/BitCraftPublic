using System.Collections.Generic;

namespace BitCraft.Global
{
    public partial class PlayerLowercaseUsernameState
    {
        public string CensoredUsernameLowercase => UserPrefs.ProfanityFilter && EntityId != Player.LocalEntityId ? ProfanityFilter.Censor(UsernameLowercase) : UsernameLowercase;

        public static PlayerLowercaseUsernameState Get(ulong entityId) => SpacetimeService.global.Db.PlayerLowercaseUsernameState.EntityId.Find(entityId);
        public static bool TryGet(ulong entityId, out PlayerLowercaseUsernameState result)
        {
            result = Get(entityId);
            return result != null;
        }

        public static PlayerLowercaseUsernameState FindByUsername(string username) => SpacetimeService.global.Db.PlayerLowercaseUsernameState.UsernameLowercase.Find(username.ToLowerInvariant());
        public static bool TryFindByUsername(string username, out PlayerLowercaseUsernameState result)
        {
            result = FindByUsername(username);
            return result != null;
        }
    }
}

namespace BitCraft.Spacetime
{
    public partial class PlayerLowercaseUsernameState
    {
        public static IEnumerable<PlayerLowercaseUsernameState> Enumerator => SpacetimeService.conn.Db.PlayerLowercaseUsernameState.Iter();
        public string CensoredUsernameLowercase => UserPrefs.ProfanityFilter && EntityId != Player.LocalEntityId ? ProfanityFilter.Censor(UsernameLowercase) : UsernameLowercase;

        public static PlayerLowercaseUsernameState Get(ulong entityId) => SpacetimeService.conn.Db.PlayerLowercaseUsernameState.EntityId.Find(entityId);
        public static bool TryGet(ulong entityId, out PlayerLowercaseUsernameState result)
        {
            result = Get(entityId);
            return result != null;
        }

        public static PlayerLowercaseUsernameState FindByUsername(string username) => SpacetimeService.conn.Db.PlayerLowercaseUsernameState.UsernameLowercase.Find(username.ToLowerInvariant());
        public static bool TryFindByUsername(string username, out PlayerLowercaseUsernameState result)
        {
            result = FindByUsername(username);
            return result != null;
        }
    }
}