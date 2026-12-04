

using BitCraft.Internationalization;

namespace BitCraft.Global
{
    public partial class DirectMessageState
    {
        public string CensoredUsername => UserPrefs.ProfanityFilter ? ProfanityFilter.Censor(Username) : Username;
        public string CensoredText => UserPrefs.ProfanityFilter ? ProfanityFilter.Censor(Text) : Text;

        public Language Language => string.IsNullOrWhiteSpace(LanguageCode) ? null : Languages.Get(LanguageCode.GetHashCode());
        public Scripts? Script => Language?.Script;

        public static DirectMessageState Get(ulong entityId) => SpacetimeService.global.Db.DirectMessageState.EntityId.Find(entityId);
        public static bool TryGet(ulong entityId, out DirectMessageState result)
        {
            result = Get(entityId);
            return result != null;
        }
    }
}