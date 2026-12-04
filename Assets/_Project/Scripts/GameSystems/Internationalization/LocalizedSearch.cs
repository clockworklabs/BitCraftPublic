using UnityEngine;

namespace BitCraft.Internationalization
{
    public static class LocalizedSearch
    {
        private static LocalizedSearchCache _cache;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            if (_cache != null)
            {
                return;
            }

            _cache = new LocalizedSearchCache(UserPrefs.Language.Value);
            UserPrefs.Language.ValueSaved += OnLanguageChanged;
            SubscriptionQueries.OnStaticDataLoaded += OnStaticDataLoaded;
        }

        private static void OnLanguageChanged(Language language) => _cache = new LocalizedSearchCache(language);

        private static void OnStaticDataLoaded() => _cache = new LocalizedSearchCache(_cache.Language);

        public static bool Matches(string sourceText, string searchText) => _cache.Matches(sourceText, searchText);
    }
}