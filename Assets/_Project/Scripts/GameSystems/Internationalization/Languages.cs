using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace BitCraft.Internationalization
{
    public static class Languages
    {
        // Sorted by ISO code (https://en.wikipedia.org/wiki/List_of_ISO_639_language_codes)
        public static readonly Language Bulgarian = new CyrillicScriptLanguage("bg", SupportLevel.ChatOnly);
        public static readonly Language Czech = new LatinScriptLanguage("cs", SupportLevel.ChatOnly);
        public static readonly Language Danish = new LatinScriptLanguage("da", SupportLevel.ChatOnly);
        public static readonly Language German = new LatinScriptLanguage("de", SupportLevel.FullySupported);
        public static readonly Language Greek = new Language("el", Scripts.Greek, SupportLevel.ChatOnly);
        public static readonly Language English = new LatinScriptLanguage("en", SupportLevel.FullySupported);
        // public static readonly Language EnglishUS = new LatinScriptLanguage("en-US", SupportLevel.FullySupported, English);
        // public static readonly Language EnglishGB = new LatinScriptLanguage("en-GB", SupportLevel.FullySupported, EnglishUS);
        public static readonly Language Spanish = new LatinScriptLanguage("es", SupportLevel.FullySupported);
        public static readonly Language Finnish = new LatinScriptLanguage("fi", SupportLevel.ChatOnly);
        public static readonly Language French = new LatinScriptLanguage("fr", SupportLevel.FullySupported);
        public static readonly Language Hungarian = new LatinScriptLanguage("hu", SupportLevel.ChatOnly);
        public static readonly Language Indonesian = new LatinScriptLanguage("id", SupportLevel.ChatOnly);
        public static readonly Language Italian = new LatinScriptLanguage("it", SupportLevel.ChatOnly);
        public static readonly Language Japanese = new Language("jp", Scripts.HiraganaKatakanaKanji, SupportLevel.FullySupported);
        public static readonly Language Korean = new Language("ko", Scripts.Hangul, SupportLevel.ChatOnly);
        public static readonly Language Dutch = new LatinScriptLanguage("nl", SupportLevel.ChatOnly);
        public static readonly Language Norwegian = new LatinScriptLanguage("no", SupportLevel.ChatOnly);
        public static readonly Language Polish = new LatinScriptLanguage("pl", SupportLevel.FullySupported);
        public static readonly Language PortuguesePortugal = new LatinScriptLanguage("pt-PT", SupportLevel.ChatOnly);
        public static readonly Language PortugueseBrazil = new LatinScriptLanguage("pt-BR", SupportLevel.FullySupported);
        public static readonly Language Romanian = new LatinScriptLanguage("ro", SupportLevel.ChatOnly);
        public static readonly Language Russian = new CyrillicScriptLanguage("ru", SupportLevel.FullySupported);
        public static readonly Language Swedish = new LatinScriptLanguage("sv", SupportLevel.ChatOnly);
        public static readonly Language Thai = new Language("th", Scripts.Thai, SupportLevel.ChatOnly);
        public static readonly Language Turkish = new LatinScriptLanguage("tr", SupportLevel.ChatOnly);
        public static readonly Language Ukrainian = new CyrillicScriptLanguage("uk", SupportLevel.ChatOnly);
        public static readonly Language Vietnamese = new LatinScriptLanguage("vi", SupportLevel.ChatOnly);
        public static readonly Language ChineseSimplified = new Language("zh-Hans", Scripts.HanziSimplified, SupportLevel.FullySupported);
        public static readonly Language ChineseTraditional = new Language("zh-Hant", Scripts.HanziTraditional, SupportLevel.FullySupported);

        public static readonly Language Default = English;

        private static List<Language> _all { get; } = new()
        {
            Bulgarian,
            Czech,
            Danish,
            German,
            Greek,
            English,
            Spanish,
            Finnish,
            French,
            Hungarian,
            Indonesian,
            Italian,
            Japanese,
            Korean,
            Dutch,
            Norwegian,
            Polish,
            PortuguesePortugal,
            PortugueseBrazil,
            Romanian,
            Russian,
            Swedish,
            Thai,
            Turkish,
            Ukrainian,
            Vietnamese,
            ChineseSimplified,
            ChineseTraditional,
        };
        private static ReadOnlyCollection<Language> _allReadOnly;
        public static ReadOnlyCollection<Language> All => _allReadOnly ??= _all.AsReadOnly();

        private static Dictionary<int, Language> Dictionary { get; }

        public static Language SystemLanguage { get; }


        static Languages()
        {
            Dictionary = new Dictionary<int, Language>();
            foreach (var language in All)
            {
                Dictionary.Add(language.HashCode, language);
            }

            SystemLanguage = UnityEngine.Application.systemLanguage switch
            {
                UnityEngine.SystemLanguage.Bulgarian => Bulgarian,
                UnityEngine.SystemLanguage.Czech => Czech,
                UnityEngine.SystemLanguage.Danish => Danish,
                UnityEngine.SystemLanguage.German => German,
                UnityEngine.SystemLanguage.Greek => Greek,
                UnityEngine.SystemLanguage.English => English,
                UnityEngine.SystemLanguage.Spanish => Spanish,
                UnityEngine.SystemLanguage.Finnish => Finnish,
                UnityEngine.SystemLanguage.French => French,
                UnityEngine.SystemLanguage.Hungarian => Hungarian,
                UnityEngine.SystemLanguage.Indonesian => Indonesian,
                UnityEngine.SystemLanguage.Italian => Italian,
                UnityEngine.SystemLanguage.Japanese => Japanese,
                UnityEngine.SystemLanguage.Korean => Korean,
                UnityEngine.SystemLanguage.Dutch => Dutch,
                UnityEngine.SystemLanguage.Norwegian => Norwegian,
                UnityEngine.SystemLanguage.Polish => Polish,
                UnityEngine.SystemLanguage.Portuguese => PortugueseBrazil,
                UnityEngine.SystemLanguage.Romanian => Romanian,
                UnityEngine.SystemLanguage.Russian => Russian,
                UnityEngine.SystemLanguage.Swedish => Swedish,
                UnityEngine.SystemLanguage.Thai => Thai,
                UnityEngine.SystemLanguage.Turkish => Turkish,
                UnityEngine.SystemLanguage.Ukrainian => Ukrainian,
                UnityEngine.SystemLanguage.Vietnamese => Vietnamese,
                UnityEngine.SystemLanguage.Chinese => ChineseSimplified,
                UnityEngine.SystemLanguage.ChineseSimplified => ChineseSimplified,
                UnityEngine.SystemLanguage.ChineseTraditional => ChineseTraditional,
                _ => Default
            };
            if (SystemLanguage.SupportLevel == SupportLevel.ChatOnly)
            {
                SystemLanguage = Default;
            }
        }

        public static Language Get(string code) => Get(code.GetHashCode());
        public static bool TryGet(string code, out Language result)
        {
            result = Get(code);
            return result != null;
        }
        public static Language Get(int hashCode) => Dictionary.GetValueOrDefault(hashCode);
        public static bool TryGet(int hashCode, out Language result)
        {
            result = Get(hashCode);
            return result != null;
        }
    }
}