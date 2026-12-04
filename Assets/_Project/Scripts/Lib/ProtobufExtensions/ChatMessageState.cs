using BitCraft.Internationalization;

namespace BitCraft.Global
{
    public partial class ChatMessageState
    {
        //public string CensoredUsername => UserPrefs.ProfanityFilter ? ProfanityFilter.Censor(Username) : Username; //I18N
        public string CensoredUsername => UserPrefs.ProfanityFilter ? ProfanityFilter.Censor(Username[(Username.IndexOf('/') + 1)..]) : Username[(Username.IndexOf('/') + 1)..];
        public string CensoredText => UserPrefs.ProfanityFilter ? ProfanityFilter.Censor(Text) : Text;

        //public Language Language => string.IsNullOrWhiteSpace(LanguageCode) ? null : Languages.Get(LanguageCode.GetHashCode()); //I18N
        public Language Language
        {
            get
            {
                int i = Username.IndexOf('/');
                if (i <= 0) return null;
                var code = Username[0..i];
                return string.IsNullOrWhiteSpace(code) ? null : Languages.Get(code.GetHashCode());
            }
        }
        public Scripts? Script => Language?.Script;

        public static ChatMessageState Get(ulong entityId) => SpacetimeService.global.Db.ChatMessageState.EntityId.Find(entityId);
        public static bool TryGet(ulong entityId, out ChatMessageState result)
        {
            result = Get(entityId);
            return result != null;
        }
    }
}

namespace BitCraft.Spacetime
{
    public partial class ChatMessageState
    {
        //public string CensoredUsername => UserPrefs.ProfanityFilter ? ProfanityFilter.Censor(Username) : Username; //I18N
        public string CensoredUsername => UserPrefs.ProfanityFilter ? ProfanityFilter.Censor(Username[(Username.IndexOf('/') + 1)..]) : Username[(Username.IndexOf('/') + 1)..];
        public string CensoredText => UserPrefs.ProfanityFilter ? ProfanityFilter.Censor(Text) : Text;

        //public Language Language => string.IsNullOrWhiteSpace(LanguageCode) ? null : Languages.Get(LanguageCode.GetHashCode()); //I18N
        public Language Language
        {
            get
            {
                int i = Username.IndexOf('/');
                if (i <= 0) return null;
                var code = Username[0..i];
                return string.IsNullOrWhiteSpace(code) ? null : Languages.Get(code.GetHashCode());
            }
        }
        public Scripts? Script => Language?.Script;

        public static ChatMessageState Get(ulong entityId) => SpacetimeService.conn.Db.ChatMessageState.EntityId.Find(entityId);
        public static bool TryGet(ulong entityId, out ChatMessageState result)
        {
            result = Get(entityId);
            return result != null;
        }
    }
}