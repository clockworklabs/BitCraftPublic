namespace BitCraft.Spacetime
{
    public partial class PlayerNoteState
    {
        public static PlayerNoteState Get(ulong entityId) => SpacetimeService.conn.Db.PlayerNoteState.EntityId.Find(entityId);

        public string CensoredText => UserPrefs.ProfanityFilter ? ProfanityFilter.Censor(Text) : Text;

        public static bool TryGet(ulong entityId, out PlayerNoteState result)
        {
            result = Get(entityId);
            return result != null;
        }
    }
}