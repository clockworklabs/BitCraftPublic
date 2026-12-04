using SpacetimeDB;

namespace BitCraft.Spacetime
{
    public partial class UserState
    {
        public static ulong GetPlayerEntityId(ReducerEventContext ev)
        {
            return GetPlayerEntityId(ev.Event.CallerIdentity);
        }

        public static ulong GetPlayerEntityId(Identity identity)
        {
            var userState = SpacetimeRegionService.Conn.Db.UserState.Identity.Find(identity);
            return userState?.EntityId ?? 0;
        }
    }
}

