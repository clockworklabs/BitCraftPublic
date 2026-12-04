using SpacetimeDB;

namespace BitCraft.Spacetime
{
    public partial class UserState
    {
        public static ulong GetPlayerEntityId(ReducerEventContext ev)
        {
            return GetPlayerEntityId(ev.Event.CallerIdentity);
        }
        
        public static ulong GetPlayerEntityId(EventContext ev)
        {
            if (ev.Event is Event<Reducer>.Reducer reducer)
            {
                return GetPlayerEntityId(reducer.ReducerEvent.CallerIdentity);
            }
            return 0;
        }

        public static ulong GetPlayerEntityId(Identity identity)
        {
            var userState = SpacetimeService.conn.Db.UserState.Identity.Find(identity);
            return userState?.EntityId ?? 0;
        }

    }
}